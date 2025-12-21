# ExaminingTheEye - Project Configuration Guide

## Overview
VR medical eye examination application for Meta Quest. Displays stereo image pairs with interactive controls for viewing, comparing, and analyzing retinal images.

---

## Project Settings

### Graphics Settings
- **Render Pipeline**: Built-in Render Pipeline (no SRP)
- **Color Space**: Linear (recommended for medical imaging)

### Tags (Edit > Project Settings > Tags and Layers > Tags)
Create these custom tags:
| Tag | Purpose |
|-----|---------|
| `ImageGroup` | Main viewing quads - supports selection, cropping, all controls |
| `SequenceGroup` | Sequence playback quads - supports sequence controls |
| `VideoGroup` | Video playback quads - supports video controls |

### Layers (Edit > Project Settings > Tags and Layers > Layers)
| Layer # | Name | Purpose |
|---------|------|---------|
| 6 | `LeftEyeLayer` | Objects visible only to left eye |
| 7 | `RightEyeLayer` | Objects visible only to right eye |

### Camera Culling Setup
- **Left Eye Camera**: Culling Mask includes Layer 6, excludes Layer 7
- **Right Eye Camera**: Culling Mask includes Layer 7, excludes Layer 6
- **Both Cameras**: Include all other layers (Default, UI, etc.)

---

## Required Shaders

### Custom/LeftEyeShader & Custom/RightEyeShader
Required properties:
```
_MainTex ("Texture", 2D)
_Contrast ("Contrast", Float) = 1.0
_Brightness ("Brightness", Float) = 0.0
_Color ("Color Tint", Color) = (1,1,1,1)
```

---

## GameObject Hierarchy

### OVRCameraRig Setup
```
OVRCameraRig
├── TrackingSpace
│   ├── CenterEyeAnchor (Camera - can be disabled)
│   ├── LeftEyeAnchor (Camera - Layer 6 in culling)
│   ├── RightEyeAnchor (Camera - Layer 7 in culling)
│   ├── LeftHandAnchor
│   │   └── LeftControllerAnchor  ← Assign to scripts as "leftHand"
│   └── RightHandAnchor
│       └── RightControllerAnchor ← Assign to scripts as "rightHand"
```

### ImageGroup Prefab Structure
```
ImageGroup (Tag: "ImageGroup")
├── LeftEyeQuad (Layer: 6, Material: LeftEyeShader)
│   └── Collider (for raycasting)
├── RightEyeQuad (Layer: 7, Material: RightEyeShader)
│   └── Collider (for raycasting)
├── NameText (TextMeshProUGUI, name contains "Name")
├── DateText (TextMeshProUGUI, name contains "Date")
└── IDText (TextMeshProUGUI, name contains "ID" or "Medical")
```

### SequenceGroup Prefab Structure
```
SequenceGroup (Tag: "SequenceGroup")
├── LeftEyeQuad (Layer: 6)
├── RightEyeQuad (Layer: 7)
├── NameText (TextMeshProUGUI)
├── DateText (TextMeshProUGUI)
└── IDText (TextMeshProUGUI)
```

### VideoGroup Prefab Structure
```
VideoGroup (Tag: "VideoGroup")
├── LeftEyeQuad (Layer: 6, with VideoPlayer or receives RenderTexture)
├── RightEyeQuad (Layer: 7)
└── StereoVideoPlayer component (if using stereo video)
```

### UI Canvas Structure
```
Canvas (World Space)
├── Content (ScrollRect content)
│   ├── Entry1 (Button + EntryData + RecordButton)
│   │   ├── Image (RawImage for thumbnail)
│   │   ├── NameText
│   │   ├── DateText
│   │   └── IDText
│   ├── Entry2...
│   └── EntryN...
└── SequenceContent (for sequence buttons)
    ├── SeqButton1 (Button + SequenceButton)
    ├── SeqButton2...
    └── SeqButtonN...
```

---

## Script Configurations

### Manager GameObject (Empty GameObject in scene)
Attach these singleton scripts:

#### RecordHandler
```
Records[] - Array of Record objects:
  - leftTexture: Texture2D
  - rightTexture: Texture2D
  - patientName: string
  - date: string
  - medicalID: string
```

#### SequenceManager
```
rightHand: RightControllerAnchor transform
interactableLayer: LayerMask (Layers 6 & 7)
defaultInterval: 3.0
minInterval: 0.5
maxInterval: 10.0
intervalSpeed: 2.0
sequencedColor: Blue
playingColor: Green
defaultColor: White
```

### Controller Scripts GameObject
Attach to an empty GameObject or OVRCameraRig:

#### StereoLaserPointer
```
leftHand: LeftControllerAnchor transform
interactableLayer: LayerMask (Layers 6 & 7)
laserColor: Red
dotSize: 0.02
outlineWidth: 0.005
disparitySpeed: 0.5
maxDisparity: 0.3
holdThreshold: 0.5
```

#### QuadSelector
```
leftHand: LeftControllerAnchor transform
interactableLayer: LayerMask (Layers 6 & 7)
highlightColor: Yellow
outlineWidth: 0.01
holdThreshold: 0.5
```

#### ThumbstickContrast
```
leftHand: LeftControllerAnchor transform
interactableLayer: LayerMask (Layers 6 & 7)
contrastSpeed: 1.0
minContrast: 0.1
maxContrast: 5.0
redSpeed: 0.5
minRed: 0.0
maxRed: 2.0
```

#### ThumbstickScaler
```
rightHand: RightControllerAnchor transform
interactableLayer: LayerMask (Layers 6 & 7)
scalingSpeed: 0.2
minScale: 0.1
maxScale: 3.0
```

#### ControllerCrop
```
rightHand: RightControllerAnchor transform
interactableLayer: LayerMask (Layers 6 & 7)
outlineColor: Yellow
outlineWidth: 0.01
outlineOffset: 0.01
minCropSize: 0.1
```

#### VideoPlaybackController
```
leftHand: LeftControllerAnchor transform
interactableLayer: LayerMask (Layers 6 & 7)
minSpeed: 0.1
maxSpeed: 2.0
speedRate: 0.5
scrubSpeed: 5.0
```

### Optional Scripts

#### EnableStereoCameras (attach to OVRCameraRig)
```
centerEyeCamera: CenterEyeAnchor Camera
leftEyeCamera: LeftEyeAnchor Camera
rightEyeCamera: RightEyeAnchor Camera
```

#### LoadEntryImages (attach to Canvas or Manager)
```
imagesFolderPath: "NewImages"
contentParent: Content transform
autoFindContent: true
```

---

## Controls Reference

### ImageGroup Controls
| Input | Action |
|-------|--------|
| Left X Button | Select/deselect ImageGroup |
| Left Y Tap | Place stereo dot |
| Left Y Hold (0.5s+) | Draw stereo rectangle |
| Left Thumbstick Y | Adjust dot/rectangle disparity |
| Left Grip + Thumbstick X | Adjust contrast |
| Left Grip + Thumbstick Y | Adjust red filter |
| Left A Button | Reset contrast/red filter |
| Right Grip Hold + Drag | Crop region |
| Right B Button | Reset crop |
| Right Thumbstick Y | Scale quads |

### SequenceGroup Controls
| Input | Action |
|-------|--------|
| Right Grip | Start/stop sequence playback |
| Right B Button | Next image in sequence |
| Right A Button | Previous image in sequence |
| Right Thumbstick Y | Adjust playback interval |
| Left Y Tap/Hold | Stereo dot/rectangle |
| Left Thumbstick Y | Adjust disparity |
| Left Grip + Thumbstick | Contrast/red filter |

### VideoGroup Controls
| Input | Action |
|-------|--------|
| Left Index Trigger | Play/pause video |
| Left Thumbstick X | Scrub frames forward/backward |
| Left Thumbstick Y | Adjust playback speed |
| Left Grip + Thumbstick | Contrast/red filter |
| Right Thumbstick Y | Scale quads |

---

## Layer Mask Configuration

For the `interactableLayer` field on scripts, create a LayerMask that includes:
- Layer 6 (LeftEyeLayer)
- Layer 7 (RightEyeLayer)

In Inspector: Click the LayerMask dropdown and check both layers.

---

## Folder Structure

```
Assets/
├── ExaminingTheEye/
│   ├── LeftEyeMaterial.mat
│   └── RightEyeMaterial.mat (if separate)
├── ExaminingTheEyeScripts/
│   ├── StereoLaserPointer.cs
│   ├── QuadSelector.cs
│   ├── ThumbstickContrast.cs
│   ├── ThumbstickScaler.cs
│   ├── ControllerCrop.cs
│   ├── SequenceManager.cs
│   ├── SequenceButton.cs
│   ├── VideoPlaybackController.cs
│   ├── RecordHandler.cs
│   ├── RecordButton.cs
│   ├── EntryData.cs
│   ├── ImageQuadLoader.cs
│   ├── LoadEntryImages.cs
│   ├── StereoVideoPlayer.cs
│   └── EnableStereoCameras.cs
├── NewImages/
│   ├── 1/
│   │   ├── image_L.jpg
│   │   └── image_R.jpg
│   ├── 2/
│   └── ...
├── LeftEyeShader.shader
├── RightEyeShader.shader
├── Prefabs/
│   ├── ImageGroup.prefab
│   ├── SequenceGroup.prefab
│   └── VideoGroup.prefab
└── Scenes/
    └── SampleScene.unity
```

---

## Build Settings

### Platform: Android
- Texture Compression: ASTC
- Minimum API Level: 29
- Target API Level: 32+
- Scripting Backend: IL2CPP
- Target Architectures: ARM64

### XR Plugin Management
- Enable: Oculus
- Stereo Rendering Mode: Multiview

### Player Settings
- Company Name: [Your Company]
- Product Name: ExaminingTheEye
- Package Name: com.yourcompany.examiningtheeye

---

## Quick Setup Checklist

1. [ ] Create Tags: ImageGroup, SequenceGroup, VideoGroup
2. [ ] Create Layers: 6=LeftEyeLayer, 7=RightEyeLayer
3. [ ] Configure camera culling masks
4. [ ] Import Meta XR SDK
5. [ ] Add OVRCameraRig to scene
6. [ ] Create/import eye shaders with _Contrast, _Brightness, _Color properties
7. [ ] Create ImageGroup prefab with proper hierarchy
8. [ ] Create Manager GameObject with RecordHandler, SequenceManager
9. [ ] Create Controller GameObject with all controller scripts
10. [ ] Assign all Transform and LayerMask references in Inspector
11. [ ] Set up UI Canvas with entry buttons
12. [ ] Populate RecordHandler.records array with textures
