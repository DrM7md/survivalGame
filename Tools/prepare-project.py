#!/usr/bin/env python3
"""Create a stable bootstrap scene and metadata for the source kit.
Unity will import USS/TSS/font files and generate their importer-specific metadata.
"""
import uuid
from pathlib import Path
root=Path(__file__).resolve().parents[1]
assets=root/'Assets'
def guid(path):return uuid.uuid5(uuid.NAMESPACE_URL,'wildhaven-source-v1/'+str(path.relative_to(root))).hex
for folder in [assets]+sorted(p for p in assets.rglob('*') if p.is_dir()):
    Path(str(folder)+'.meta').write_text('fileFormatVersion: 2\nguid: '+guid(folder)+'\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
for file in assets.rglob('*.cs'):
    Path(str(file)+'.meta').write_text('fileFormatVersion: 2\nguid: '+guid(file)+'\nMonoImporter:\n  externalObjects: {}\n  serializedVersion: 2\n  defaultReferences: []\n  executionOrder: 0\n  icon: {fileID: 0}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
for file in assets.rglob('*.asmdef'):
    Path(str(file)+'.meta').write_text('fileFormatVersion: 2\nguid: '+guid(file)+'\nAssemblyDefinitionImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
scene=assets/'Wildhaven/Scenes/PineValley.unity'
script_guid=guid(assets/'Wildhaven/Scripts/GameSession.cs')
scene.write_text('''%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!1 &1000
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  serializedVersion: 6
  m_Component:
  - component: {fileID: 1001}
  - component: {fileID: 1002}
  m_Layer: 0
  m_Name: Wildhaven Game
  m_TagString: Untagged
  m_Icon: {fileID: 0}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &1001
Transform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: 1000}
  serializedVersion: 2
  m_LocalRotation: {x: 0, y: 0, z: 0, w: 1}
  m_LocalPosition: {x: 0, y: 0, z: 0}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_ConstrainProportionsScale: 0
  m_Children: []
  m_Father: {fileID: 0}
  m_LocalEulerAnglesHint: {x: 0, y: 0, z: 0}
--- !u!114 &1002
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: 1000}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: SCRIPT_GUID, type: 3}
  m_Name: 
  m_EditorClassIdentifier: 
--- !u!1660057539 &9223372036854775807
SceneRoots:
  m_ObjectHideFlags: 0
  m_Roots:
  - {fileID: 1001}
'''.replace('SCRIPT_GUID',script_guid))
Path(str(scene)+'.meta').write_text('fileFormatVersion: 2\nguid: '+guid(scene)+'\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
(root/'ProjectSettings/EditorBuildSettings.asset').write_text('''%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!1045 &1
EditorBuildSettings:
  m_ObjectHideFlags: 0
  serializedVersion: 2
  m_Scenes:
  - enabled: 1
    path: Assets/Wildhaven/Scenes/PineValley.unity
    guid: SCENE_GUID
  m_configObjects: {}
'''.replace('SCENE_GUID',guid(scene)))
print('Prepared bootstrap scene and stable script GUIDs.')
