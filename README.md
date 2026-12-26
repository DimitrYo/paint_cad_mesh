# Paint CAD Mesh

Paint CAD Mesh is a Windows Forms editor for drawing polylines, cylinders and spheres in three linked views. Draw a cylinder in **XZ** and you’ll see its side in **YZ** and circular base in **XY**. Editing any view changes the same drawing.

| Original sample | After moving the sphere in YZ |
| :---: | :---: |
| ![The orange sphere sits on a blue stand in the XZ, YZ and XY views.](docs/screenshots/stand.png) | ![The grid is visible and the selected sphere has moved right in YZ and down in XY. Its X coordinate is unchanged.](docs/screenshots/move-sphere.png) |

## Run on Windows

Install the [Windows x64 .NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0) to build from source. From the repository root, run these commands in PowerShell.

```powershell
dotnet build -c Release
dotnet run --project 01_Yovchev_208 -c Release --no-build
```

For a published copy, install the .NET 11 **Desktop Runtime** for Windows, keep the published files together and launch `PaintCadMesh.exe`. The app uses Windows Forms and runs on Windows.

## Try a drawing

1. Choose **File → Open** and select [examples/stand.my3d](examples/stand.my3d).
2. Click the arrow on the toolbar, then drag the orange sphere in **YZ**. Watch the Y and Z coordinates change in the other views while X stays fixed.
3. Right-click the sphere and choose **Size Options**. Enter exact center coordinates and a radius. For cylinders, Z is the base coordinate and height extends upward from the base.
4. Choose **File → Save As** to keep a separate copy.

To inspect the stand itself, select the narrow cylinder under the sphere. Open **Size Options** or **Fill Style** from its right-click menu. Press **Ctrl+G** to set grid spacing and snapping.

| Cylinder dimensions | Gradient fill | Grid settings |
| :---: | :---: | :---: |
| ![Size Options with radius 27 and height 89.](docs/screenshots/size-options.png) | ![Fill Style showing the cylinder's light blue to teal gradient.](docs/screenshots/fill-style.png) | ![Grid Settings with a spacing of 20 and snapping enabled.](docs/screenshots/grid-settings.png) |

## Drawing and editing

| Task | Gesture or command |
| --- | --- |
| Draw a polyline | Choose **Figures → Polyline**. Click each vertex and double-click the last point to finish. |
| Draw a solid | Choose **Cylinder** or **Sphere** and drag. In XZ and YZ, a cylinder's width sets its diameter and the vertical distance sets its height. In XY, a new cylinder starts with height equal to diameter. |
| Move or resize | Use **Select** and drag a shape, a polyline vertex or the blue square beside the selection. Drag a line segment to move the whole polyline. |
| Change styles | Choose **Tools → Line Style** or **Fill Style**. Changes apply to the selection. Click empty space in Select mode to set defaults for new shapes. The two toolbar swatches change just the colors. |
| Set the canvas color | Choose **Tools → Background Style**. The background is saved in the drawing. |
| Align to a grid | Press **Ctrl+G**, turn on **Show grid**, choose spacing from 10 to 40, then enable **Snap to grid**. |
| Zoom | Use the magnifying glasses or **Ctrl + =** and **Ctrl + -**. Zoom ranges from 25% to 400%. |
| Cancel an unfinished gesture | Press **Esc**. Only completed shapes are saved. |
| Select all or delete | **Ctrl+A** selects all shapes. **Delete** removes the selection. |
| Manage files | **Ctrl+N** creates a new drawing, **Ctrl+O** opens one, **Ctrl+S** saves and **Ctrl+Shift+S** saves a copy. |

The letters in the upper-left corner of each view identify the horizontal and vertical axes. The origin is at the top left. Coordinates increase to the right and downward. When you create a point, the hidden coordinate initially follows the horizontal coordinate. Use another view or **Size Options** to adjust it.

## File compatibility

New `.my3d` files use version 1 of the JSON drawing format. The asterisk in the title bar marks unsaved changes. A save writes a temporary file beside the destination and replaces the destination only after writing succeeds.

The editor can import binary `.my3d` files from the .NET Framework edition. It reads the original shape records and opens the result as an unsaved drawing. **Choose a new filename** when saving. The previous app cannot open JSON files. If an import fails, the current drawing stays open.

Drawings are limited to 16 MiB, 10,000 shapes and 100,000 polyline vertices in total. Coordinates range from −100,000 to 100,000. Radii and heights range from 1 to 100,000. Zoom, grid settings and selections are temporary.

## Build, test and publish locally

The regression suite is a Windows console application. It exercises geometry, file handling, legacy import, dialogs and WinForms mouse and paint events. It returns a nonzero exit code on failure.

From the source directory, run `check.ps1` in PowerShell to build in Release mode with warnings treated as errors and run the regression suite.

```powershell
.\check.ps1
```

Use `.\check.ps1 -Publish` to also create a local build in `01_Yovchev_208\bin\Release\net11.0-windows\publish\` after the checks pass. The script does not upload files or deploy the app.

## License

This update uses the [MIT + No Claude License (MITNC-1.0)](LICENSE). Section 2 defines the exclusion for Anthropic and related parties. See the [upstream license text](https://github.com/the-shop/mitnc/blob/v1.1/versions/MITNC-1.0/LICENSE).

The [original revision](https://github.com/DimitrYo/paint_cad_mesh/tree/b1e94c1a6624be936d613b9a9a3e3218075444a4) was distributed under [Apache License 2.0](LICENSE-APACHE). That license is retained for the original material.
