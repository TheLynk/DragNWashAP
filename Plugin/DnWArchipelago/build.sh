#!/bin/sh
# Builds the mod with Mono (mcs). UNITY = folder with the UnityEngine modules, MULTICLIENT = folder with
# Archipelago.MultiClient.Net.dll (net45) and Newtonsoft.Json.dll. Output: bin/
set -e
cd "$(dirname "$0")"
mkdir -p bin
REFS=""
for m in CoreModule IMGUIModule PhysicsModule AnimationModule AudioModule TextRenderingModule; do REFS="$REFS -r:$UNITY/UnityEngine.$m.dll"; done
mcs -langversion:7 -target:library -optimize+ -out:bin/DnWArchipelago.dll -r:System.Core.dll $REFS \
  -r:"$MULTICLIENT/Archipelago.MultiClient.Net.dll" -r:"$MULTICLIENT/Newtonsoft.Json.dll" -r:../DnWAPProbe/stub/DnWModLoader.dll \
  src/*/*.cs
