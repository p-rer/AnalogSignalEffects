from pathlib import Path
import re
import sys

ROOT = Path(__file__).resolve().parents[1]
NAMES = [
    "SyncLoss",
    "TrackingError",
    "SignalGhosting",
    "CrossColor",
    "ColorBurstFailure",
    "TapeDropout",
    "HeadSwitchingNoise",
    "FilmDamage",
    "ColorPhaseDistortion",
    "AnalogSignalInterference",
]

HLSL_RESERVED_IDENTIFIERS = {
    "asm", "asm_fragment", "bool", "break", "buffer", "byteaddressbuffer",
    "case", "cbuffer", "centroid", "class", "column_major", "compile",
    "compile_fragment", "const", "continue", "default", "discard", "do",
    "double", "else", "extern", "false", "for", "groupshared", "half",
    "if", "in", "inline", "inout", "int", "interface", "line", "lineadj",
    "matrix", "namespace", "nointerpolation", "noperspective", "NULL",
    "out", "packoffset", "pass", "pixelfragment", "point", "pointstream",
    "precise", "return", "row_major", "sampler", "shared", "snorm",
    "stateblock", "stateblock_state", "static", "string", "struct",
    "switch", "tbuffer", "technique", "technique10", "texture",
    "texture1D", "texture1DArray", "texture2D", "texture2DArray",
    "texture3D", "textureCube", "true", "typedef", "uint", "uniform",
    "unorm", "unsigned", "vector", "vertexfragment", "void", "volatile",
    "while",
}

errors = []

def fail(message: str) -> None:
    errors.append(message)

# Shared infrastructure is part of the compile-time contract for every effect.
shared_type_files = {
    "ISignalShader": ROOT / "AnalogSignalEffects" / "SignalEffectInfrastructure.cs",
    "SignalEffectProcessor": ROOT / "AnalogSignalEffects" / "SignalEffectInfrastructure.cs",
    "SignalShaderResources": ROOT / "AnalogSignalEffects" / "SignalEffectInfrastructure.cs",
    "SignalRect": ROOT / "AnalogSignalEffects" / "SignalEffectInfrastructure.cs",
    "SignalSceneBounds": ROOT / "AnalogSignalEffects" / "SignalEffectInfrastructure.cs",
    "SignalShaderBase": ROOT / "AnalogSignalEffects" / "SignalShaderBase.cs",
}
for type_name, source_path in shared_type_files.items():
    if not source_path.exists():
        fail(f"missing shared C# source: {source_path.relative_to(ROOT)}")
        continue
    source = source_path.read_text(encoding="utf-8-sig")
    if not re.search(rf"\b(?:class|interface|struct)\s+{re.escape(type_name)}\b", source):
        fail(f"shared C# type '{type_name}' is not declared in {source_path.relative_to(ROOT)}")


shader_base_path = ROOT / "AnalogSignalEffects" / "SignalShaderBase.cs"
if shader_base_path.exists():
    shader_base = shader_base_path.read_text(encoding="utf-8-sig")
    if "D2D1CustomShaderEffectBase, ISignalShader" not in shader_base:
        fail("SignalShaderBase must derive from D2D1CustomShaderEffectBase and implement ISignalShader")
    for required in (
        "Create<T>(devices)",
        "base.SetInput(0, input, true)",
        "GetImageLocalBounds(input)",
        "GetDpi(out var dpiX, out var dpiY)",
        "SignalSceneBounds.From(imageBounds, dpiX / 96f, dpiY / 96f)",
        "SetValue(index, values[index])",
    ):
        if required not in shader_base:
            fail(f"SignalShaderBase is missing required adapter operation: {required}")


for name in NAMES:
    cs_path = ROOT / "AnalogSignalEffects" / f"{name}.cs"
    hlsl_path = ROOT / "AnalogSignalEffects.Shader" / f"{name}.hlsl"
    if not cs_path.exists():
        fail(f"missing C# effect: {cs_path.relative_to(ROOT)}")
        continue
    if not hlsl_path.exists():
        fail(f"missing HLSL shader: {hlsl_path.relative_to(ROOT)}")
        continue

    cs = cs_path.read_text(encoding="utf-8-sig")
    hlsl = hlsl_path.read_text(encoding="utf-8-sig")

    property_matches = re.findall(
        r"\[CustomEffectProperty\(PropertyType\.Float,\s*(\d+)\)\]\s*public float (\w+)",
        cs,
    )
    property_ids = [int(index) for index, _ in property_matches]
    property_names = [name for _, name in property_matches]
    scene_fields = ["SceneLeft", "SceneTop", "SceneWidth", "SceneHeight"]
    if property_ids != list(range(len(property_ids))):
        fail(f"{name}: C# custom property IDs are not contiguous: {property_ids}")

    hlsl_names = re.findall(r"float\s+(\w+)\s*:\s*packoffset", hlsl)
    shader_property_names = [field for field in hlsl_names if field not in scene_fields]
    effect_property_names = [field for field in property_names if field not in scene_fields]
    if effect_property_names != shader_property_names:
        fail(f"{name}: C# properties {property_names} do not match HLSL effect properties {shader_property_names}")

    struct_match = re.search(r"private struct Constants\s*\{([\s\S]*?)\n\s*\}", cs)
    if not struct_match:
        fail(f"{name}: Constants struct not found")
        continue

    struct_fields = []
    field_pattern = r"public (?:float\s+([^;]+)|SignalSceneBounds\s+SceneBounds);"
    for match in re.finditer(field_pattern, struct_match.group(1)):
        if match.group(1):
            struct_fields.extend(part.strip() for part in match.group(1).split(","))
        else:
            struct_fields.extend(scene_fields)

    if struct_fields[:len(hlsl_names)] != hlsl_names:
        fail(f"{name}: C# struct field order does not match HLSL cbuffer order")
    if len(struct_fields) % 4 != 0:
        fail(f"{name}: C# constant buffer has {len(struct_fields)} floats; expected a 16-byte aligned size")
    if "float4 main(" not in hlsl:
        fail(f"{name}: HLSL pixel shader entry point 'main' is missing")

    # Catch reserved words accidentally used as declared identifiers before FXC is invoked.
    declaration_pattern = (
        r"\b(?:float(?:[1-4](?:x[1-4])?)?|half(?:[1-4](?:x[1-4])?)?|"
        r"int[1-4]?|uint[1-4]?|bool|double[1-4]?)\s+([A-Za-z_]\w*)"
    )
    for match in re.finditer(declaration_pattern, hlsl):
        identifier = match.group(1)
        if identifier in HLSL_RESERVED_IDENTIFIERS:
            fail(f"{name}: HLSL reserved identifier used as a declaration name: {identifier}")

    neutral_bypass_markers = {
        "SyncLoss": "HorizontalInstability <= 0.0",
        "TrackingError": "Displacement <= 0.0 && LumaNoise <= 0.0",
        "SignalGhosting": "gain1 <= 0.0 && gain2 <= 0.0",
        "CrossColor": "Sensitivity <= 0.0",
        "ColorBurstFailure": "ChromaGain <= 0.0",
        "TapeDropout": "Count <= 0.0",
        "HeadSwitchingNoise": "HorizontalJitter <= 0.0 && NoiseAmount <= 0.0 && EdgeIrregularity <= 0.0",
        "FilmDamage": "ScratchDensity <= 0.0 && DustDensity <= 0.0",
        "ColorPhaseDistortion": "abs(HorizontalPhase)",
        "AnalogSignalInterference": "Strength <= 0.0",
    }
    if neutral_bypass_markers[name] not in hlsl:
        fail(f"{name}: exact neutral-input bypass is missing")

    if "[VideoEffect(" not in cs or "isAviUtlSupported: false" not in cs:
        fail(f"{name}: VideoEffect registration or EXO support declaration is missing")
    if "new SignalEffectProcessor(" not in cs:
        fail(f"{name}: shared YMM4 effect processor is not used")

    shader_type = f"{name}Shader"
    expected_base = rf"\bclass\s+{shader_type}\s*:\s*SignalShaderBase<{shader_type}\.EffectImpl>"
    if not re.search(expected_base, cs):
        fail(f"{name}: shader wrapper does not inherit the typed SignalShaderBase")
    if "public sealed class EffectImpl : D2D1CustomShaderEffectImplBase<EffectImpl>" not in cs:
        fail(f"{name}: Direct2D EffectImpl declaration or accessibility is invalid")
    if "public EffectImpl()" not in cs:
        fail(f"{name}: Direct2D EffectImpl parameterless constructor is missing")
    if "base.MapOutputRectToInputRects" not in cs:
        fail(f"{name}: Direct2D input-rectangle mapping is not preserved")
    if name != "SignalGhosting" and "MapInputRectsToOutputRect" in cs:
        fail(f"{name}: tile callback rectangles must not be used as full-image bounds")

    if '#include "AnalogSignalCommon.hlsli"' not in hlsl:
        fail(f"{name}: shared signal helper include is missing")

# Spatial pattern coordinates must be independent of Direct2D's per-tile input texture coordinates.
TILE_PATTERN_EFFECTS = {
    "SyncLoss",
    "TrackingError",
    "CrossColor",
    "ColorBurstFailure",
    "TapeDropout",
    "HeadSwitchingNoise",
    "FilmDamage",
    "ColorPhaseDistortion",
    "AnalogSignalInterference",
}
for name in TILE_PATTERN_EFFECTS:
    hlsl = (ROOT / "AnalogSignalEffects.Shader" / f"{name}.hlsl").read_text(encoding="utf-8-sig")
    if "SCENE_POSITION" not in hlsl:
        fail(f"{name}: tile-stable scene-space coordinate input is missing")
    if re.search(r"\bfloor\s*\(\s*uv0\.[xy]", hlsl):
        fail(f"{name}: a procedural coordinate is derived from TEXCOORD0")

SCENE_RECT_EFFECTS = TILE_PATTERN_EFFECTS
for name in SCENE_RECT_EFFECTS:
    cs = (ROOT / "AnalogSignalEffects" / f"{name}.cs").read_text(encoding="utf-8-sig")
    hlsl = (ROOT / "AnalogSignalEffects.Shader" / f"{name}.hlsl").read_text(encoding="utf-8-sig")
    if not re.search(r"sceneBoundsPropertyIndex:\s*\d+", cs):
        fail(f"{name}: full-image scene-bound property indices are not configured")
    for field in ("SceneLeft", "SceneTop", "SceneWidth", "SceneHeight"):
        if f"public float {field} " not in cs:
            fail(f"{name}: full-image scene-bound property {field} is missing")
    if not re.search(r"(?:scene|scenePosition)\.xy\s*-\s*float2\(SceneLeft,\s*SceneTop\)", hlsl):
        fail(f"{name}: absolute scene position is not converted to image-local coordinates")
    for field in ("SceneLeft", "SceneTop", "SceneWidth", "SceneHeight"):
        if not re.search(rf"float\s+{field}\s*:\s*packoffset", hlsl):
            fail(f"{name}: HLSL scene-bound field {field} is missing")
    if re.search(r"1\.0\s*/\s*max\(uv0\.[zw]", hlsl):
        fail(f"{name}: image dimensions are incorrectly inferred from tile texel scale")
    if re.search(r"scene\.y\s*\*\s*uv0\.w|scene\.x\s*\*\s*uv0\.z", hlsl):
        fail(f"{name}: absolute scene coordinates are incorrectly normalized with TEXCOORD0 scale")

if "imageUv.y-bandCenter" not in (ROOT / "AnalogSignalEffects.Shader" / "TrackingError.hlsl").read_text(encoding="utf-8-sig"):
    fail("TrackingError: band position is not measured from the image top edge")
if "densityRandom" not in (ROOT / "AnalogSignalEffects.Shader" / "FilmDamage.hlsl").read_text(encoding="utf-8-sig"):
    fail("FilmDamage: dust density must use a random value independent of dust position")
if "dustCellSize" not in (ROOT / "AnalogSignalEffects.Shader" / "FilmDamage.hlsl").read_text(encoding="utf-8-sig"):
    fail("FilmDamage: dust must use a full-frame spatial cell distribution")
film_damage_hlsl = (ROOT / "AnalogSignalEffects.Shader" / "FilmDamage.hlsl").read_text(encoding="utf-8-sig")
for marker in ("ASE_FilmScratch", "lightDamage", "stainDamage", "weaveRotation", "slowFlicker", "fastFlicker"):
    if marker not in film_damage_hlsl:
        fail(f"FilmDamage: improved film defect model is missing {marker}")
head_switch_cs = (ROOT / "AnalogSignalEffects" / "HeadSwitchingNoise.cs").read_text(encoding="utf-8-sig")
head_switch_hlsl = (ROOT / "AnalogSignalEffects.Shader" / "HeadSwitchingNoise.hlsl").read_text(encoding="utf-8-sig")
if "public Animation Speed" in head_switch_cs or "MotionOffset" in head_switch_hlsl:
    fail("HeadSwitchingNoise: nonphysical independent horizontal drift control remains")
if '[AnimationSlider("F0", "px", 1, 500)]' not in head_switch_cs or "new(12, 1, 500)" not in head_switch_cs:
    fail("HeadSwitchingNoise: band height must use the 1-500px range with a 12px default")
if "SceneHeight - 1.0 - lineIndex" not in head_switch_hlsl:
    fail("HeadSwitchingNoise: lower band is not positioned from the full image bottom")
if "boundaryRow" not in head_switch_hlsl or "upperLine" not in head_switch_hlsl or "inFragment" not in head_switch_hlsl:
    fail("HeadSwitchingNoise: partial scanline contamination is missing")
if "bandOffset" not in head_switch_hlsl:
    fail("HeadSwitchingNoise: temporal vertical switching-point instability is missing")
if "edgeVariation" in head_switch_hlsl or "smoothstep(boundary" in head_switch_hlsl:
    fail("HeadSwitchingNoise: the old wavy band-boundary model remains")
if "SignalRect.Expand(outputRect, constants.HorizontalJitter, 2f)" not in head_switch_cs:
    fail("HeadSwitchingNoise: input rectangle does not include preceding scanline samples")
ghosting_hlsl = (ROOT / "AnalogSignalEffects.Shader" / "SignalGhosting.hlsl").read_text(encoding="utf-8-sig")
if "weightedRgb / max(weightedAlpha" not in ghosting_hlsl:
    fail("SignalGhosting: echo mixture is not alpha-weight normalized")

# Pixel velocity is a signed spatial displacement, not a temporal rate multiplier.
MOTION_SPEED_EFFECTS = {
    "TrackingError": "imagePosition.y-MotionOffset",
    "AnalogSignalInterference": "imagePosition.x-MotionOffset",
    "ColorPhaseDistortion": "(imagePosition.x-MotionOffset)",
    "FilmDamage": "imagePosition + gateOffset - float2(0.0, MotionOffset)",
}
for name, shader_motion in MOTION_SPEED_EFFECTS.items():
    cs = (ROOT / "AnalogSignalEffects" / f"{name}.cs").read_text(encoding="utf-8-sig")
    hlsl = (ROOT / "AnalogSignalEffects.Shader" / f"{name}.hlsl").read_text(encoding="utf-8-sig")
    if '[AnimationSlider("F1", "px/frame", -20, 20)]' not in cs:
        fail(f"{name}: signed px/frame editor range is missing")
    if "new(1, -20, 20)" not in cs:
        fail(f"{name}: px/frame default or animation range is inconsistent")
    if "new AnimationMotionIntegrator(() => Speed)" not in cs or "motion.GetDisplacement(frame, duration, fps)" not in cs:
        fail(f"{name}: animated speed is not accumulated frame by frame")
    if shader_motion not in hlsl:
        fail(f"{name}: HLSL does not apply the accumulated displacement to scene coordinates")

# Time-dependent patterns should not jump between integer time buckets.
for name in NAMES:
    hlsl = (ROOT / "AnalogSignalEffects.Shader" / f"{name}.hlsl").read_text(encoding="utf-8-sig")
    if re.search(r"\bfloor\s*\(\s*(?:t|TimeSeconds)\s*\*", hlsl):
        fail(f"{name}: abrupt integer time bucket remains")

SEED_LABEL_EFFECTS = {
    "TrackingError",
    "AnalogSignalInterference",
    "ColorPhaseDistortion",
    "HeadSwitchingNoise",
    "FilmDamage",
    "TapeDropout",
    "ColorBurstFailure",
}
for name in SEED_LABEL_EFFECTS:
    cs = (ROOT / "AnalogSignalEffects" / f"{name}.cs").read_text(encoding="utf-8-sig")
    if 'Display(Name = "シード"' not in cs or "模様の種" in cs:
        fail(f"{name}: seed label is not standardized")

csproj = (ROOT / "AnalogSignalEffects" / "AnalogSignalEffects.csproj").read_text(encoding="utf-8-sig")
vcxproj = (ROOT / "AnalogSignalEffects.Shader" / "AnalogSignalEffects.Shader.vcxproj").read_text(encoding="utf-8-sig")
for name in NAMES:
    expected_output = f'<ObjectFileOutput>$(ProjectDir)..\\$(Configuration)\\{name}.cso</ObjectFileOutput>'
    if expected_output not in vcxproj:
        fail(f"{name}: HLSL output path does not match the C# embedded-resource path")
if 'Name="CreateShaderOutputDirectory"' not in vcxproj:
    fail("HLSL output directory creation target is missing")
for name in NAMES:
    if f"{name}.cso" not in csproj:
        fail(f"{name}: compiled shader resource is not embedded by the C# project")
    if f'{name}.hlsl' not in vcxproj:
        fail(f"{name}: HLSL file is not registered in the shader project")

shader_files = list((ROOT / "AnalogSignalEffects.Shader").glob("*.hlsl"))
if len(shader_files) != len(NAMES):
    fail(f"expected {len(NAMES)} HLSL effect files, found {len(shader_files)}")

if errors:
    print("\n".join(f"ERROR: {error}" for error in errors))
    sys.exit(1)

print(f"Source validation passed: {len(NAMES)} effects, C#/HLSL property order, constant-buffer alignment, and project registrations.")
