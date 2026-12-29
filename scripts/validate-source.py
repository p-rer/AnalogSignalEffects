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

errors = []

def fail(message: str) -> None:
    errors.append(message)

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
    if property_ids != list(range(len(property_ids))):
        fail(f"{name}: C# custom property IDs are not contiguous: {property_ids}")

    hlsl_names = re.findall(r"float\s+(\w+)\s*:\s*packoffset", hlsl)
    if property_names != hlsl_names:
        fail(f"{name}: C# properties {property_names} do not match HLSL cbuffer {hlsl_names}")

    struct_match = re.search(r"private struct Constants\s*\{([\s\S]*?)\n\s*\}", cs)
    if not struct_match:
        fail(f"{name}: Constants struct not found")
        continue

    struct_fields = []
    for declaration in re.findall(r"public float\s+([^;]+);", struct_match.group(1)):
        struct_fields.extend(part.strip() for part in declaration.split(","))

    if struct_fields[:len(hlsl_names)] != hlsl_names:
        fail(f"{name}: C# struct field order does not match HLSL cbuffer order")
    if len(struct_fields) % 4 != 0:
        fail(f"{name}: C# constant buffer has {len(struct_fields)} floats; expected a 16-byte aligned size")
    if "float4 main(" not in hlsl:
        fail(f"{name}: HLSL pixel shader entry point 'main' is missing")

    if "[VideoEffect(" not in cs or "isAviUtlSupported: false" not in cs:
        fail(f"{name}: VideoEffect registration or EXO support declaration is missing")
    if "new SignalEffectProcessor(" not in cs:
        fail(f"{name}: shared YMM4 effect processor is not used")
    if "base.MapInputRectsToOutputRect" not in cs or "base.MapOutputRectToInputRects" not in cs:
        fail(f"{name}: Direct2D base rectangle mapping is not preserved")

    if name != "SyncLoss" and '#include "AnalogSignalCommon.hlsli"' not in hlsl:
        fail(f"{name}: shared signal helper include is missing")

csproj = (ROOT / "AnalogSignalEffects" / "AnalogSignalEffects.csproj").read_text(encoding="utf-8-sig")
vcxproj = (ROOT / "AnalogSignalEffects.Shader" / "AnalogSignalEffects.Shader.vcxproj").read_text(encoding="utf-8-sig")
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
