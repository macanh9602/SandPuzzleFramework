# MCP Sand Framework - Quick Start Guide

Welcome to the MCP Sand Framework! This package provides a highly optimized, fully featured sand simulation pipeline for Unity, built entirely on standard technologies (UI Toolkit, Burst, Jobs).

## 1. Directory Structure

- `Runtime/`: Core simulation logic, Jobs, and Visual Renderers. Completely decoupled from the Editor.
- `Editor/`: The `SandBakeEditorWindow` (UI Toolkit) and its associated Bake Pipeline and Validators.
- `Resources/`: Contains the `DefaultBakePreset.asset` which is automatically generated and loaded.
- `Samples/`: Contains basic prefabs and scenes to get you started immediately.

## 2. Baking Your First Sand Asset

1. Open the tool via **Tools -> SandJob -> Sand Bake Tool (UI Toolkit)**.
2. Drag and drop any 2D sprite or texture into the **Source Texture** field.
3. The tool will automatically validate your texture. If there are warnings (e.g. Compression enabled, Mipmaps enabled, not Readable), click **Auto Fix Import Settings**.
4. The tool automatically assigns the `DefaultBakePreset` from your Resources folder. You can tweak parameters and create new presets.
5. Watch the **Live Preview** and **Stats Panel** update in real time.
6. Click **Bake Asset**. Your `SandDataAsset` will be generated in the specified Output folder.

## 3. Running the Simulation

1. Open the Sample Scene provided in `Assets/MCP/SandFramework/Samples/DemoScene`.
2. Locate the `SandSimulationRenderer` prefab in the scene.
3. Assign your newly baked `SandDataAsset` to the `Sand Data` field on the `SandSimulation` component.
4. Press **Play**. You can now click or drag your mouse across the sand to interact with it!

## 4. Understanding Presets

Presets (`SandBakePresetProfile`) allow you to standardize your baking process.
- **Upscale Multiplier**: Increases the resolution of the final simulation grid without needing a higher-res source image.
- **Color Stats Tolerance**: Groups similar colors together for more concise UI reporting.
- **Image Filter Settings**: Configure how alpha thresholds and blank pixels are handled during the coordinate conversion process.

## 5. Scaling and Batching

The Sand Framework is built to be headless-ready. All validation and baking logic is separated into single-responsibility static controllers (e.g., `SandBakePipeline`, `SandBakeValidator`). This means you can easily script bulk imports and batch baking operations without relying on the Editor Window.
