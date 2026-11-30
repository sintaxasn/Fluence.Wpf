# Control gallery

The gallery is a runnable WPF application with examples of Fluence.Wpf controls, themes, accents, and window chrome. Its pages show live controls alongside example source. It targets `net472` and `net10.0-windows10.0.26100.0`.

From the repository root, run a specific target:

```powershell
dotnet run --project Fluence.Wpf.Demo/Fluence.Wpf.Demo.csproj -c Debug -f net10.0-windows10.0.26100.0
```

Use `-f net472` to run the .NET Framework build. In `App.xaml.cs`, `OnStartup` applies the Fluence theme and system accent before creating `MainWindow`. `MainWindow` hosts the navigation shell. Examples and their shared [sample card](Pages/DemoSampleControl.xaml) live under `Pages/`.

For the setup behind the example, see the [first WPF application tutorial](https://fluencewpf.com/docs/tutorials/first-wpf-app). Browse the [control catalog](https://fluencewpf.com/docs/controls), [theming guide](https://fluencewpf.com/docs/theming), or full [documentation index](https://fluencewpf.com/docs) for consumer guidance.

## Finding a control

Search for a control such as **RatingControl** and press Enter to focus its live example. To browse, use the six control families shared by Home and the navigation pane. **Design** collects colors, icons, typography, acrylic, and accessibility. **Gallery Settings** changes the running application's theme, accent, and backdrop.

Open [Inputs](Pages/GalleryInputsPage.xaml) to compare Slider and RangeSelector, [Data](Pages/GalleryDataPage.xaml) for FlipView, ItemContainer, and MetadataControl, or [Layout](Pages/GalleryLayoutPage.xaml) for GridSplitter, PropertySizer, and SwitchPresenter. On pages with several examples, use **On this page** to jump to one. Try the control, then expand **Source code** to copy its XAML or C#.

## Acrylic examples

Under **Design**, open [Acrylic](Pages/GalleryAcrylicPage.xaml) to see the default material, customize its tint and fallback color, and compare tint opacity with luminosity opacity.

Under **Colors > Background**, compare the live Default and Base swatches in **Acrylic Background** and **Accent Acrylic Background**. Each swatch paints its own acrylic material and copies the corresponding solid fallback brush key. The accent pair follows the accent you select in **Settings**.

## Visual examples

The captures show the gallery home, button samples, and status controls in Light and Dark. Each featured Home card uses acrylic on its own rounded surface above the solid catalog. The software-rendered Home images show the opaque fallback.

| Gallery home | Buttons | Status controls |
| --- | --- | --- |
| ![Gallery home in light mode](https://raw.githubusercontent.com/sintaxasn/Fluence.Wpf.Website/main/docs/screenshots/gallery-home-light.png)<br>Light | ![Button controls in light mode](https://raw.githubusercontent.com/sintaxasn/Fluence.Wpf.Website/main/docs/screenshots/gallery-buttons-light.png)<br>Light | ![Status controls in light mode](https://raw.githubusercontent.com/sintaxasn/Fluence.Wpf.Website/main/docs/screenshots/gallery-status-light.png)<br>Light |
| ![Gallery home in dark mode](https://raw.githubusercontent.com/sintaxasn/Fluence.Wpf.Website/main/docs/screenshots/gallery-home-dark.png)<br>Dark | ![Button controls in dark mode](https://raw.githubusercontent.com/sintaxasn/Fluence.Wpf.Website/main/docs/screenshots/gallery-buttons-dark.png)<br>Dark | ![Status controls in dark mode](https://raw.githubusercontent.com/sintaxasn/Fluence.Wpf.Website/main/docs/screenshots/gallery-status-dark.png)<br>Dark |
