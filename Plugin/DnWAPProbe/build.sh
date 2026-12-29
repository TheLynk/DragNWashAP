#!/bin/sh
# Compile la sonde DnW AP Probe (Mono mcs).
# UNITY_LIB : dossier avec les DLL UnityEngine (net45) du jeu ou d'un Unity 6000.3.
UNITY_LIB=${UNITY_LIB:-./unity/lib/net45}
mcs -target:library -out:DnWAPProbe.dll \
  -r:stub/DnWModLoader.dll \
  -r:$UNITY_LIB/UnityEngine.CoreModule.dll -r:$UNITY_LIB/UnityEngine.IMGUIModule.dll \
  -r:$UNITY_LIB/UnityEngine.PhysicsModule.dll -r:$UNITY_LIB/UnityEngine.AnimationModule.dll \
  -r:$UNITY_LIB/UnityEngine.ParticleSystemModule.dll -r:System.Core.dll \
  src/Probe.cs src/WriteTests.cs src/Menu.cs
