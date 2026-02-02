# MicroTracker .NET MAUI Project

## Setup Instructions
1. Create a new .NET MAUI project in Visual Studio named "MicroTracker".
2. Install NuGet packages:
   - CommunityToolkit.Mvvm
   - sqlite-net-pcl
   - System.Text.Json (if not already included)
3. Update Resources/Styles/Colors.xaml with provided colors.
4. Update Platforms/Android/AndroidManifest.xml by adding the permissions inside <manifest>.
5. Add the provided files to their respective folders (create folders as needed).
6. In each View's .xaml.cs, set BindingContext to the corresponding ViewModel and call load command in OnAppearing (as shown in examples).
7. Add icons to Resources/Images for TabBar (home.png, stats.png, edit.png, settings.png) or replace with your own.
8. Build and run on Android (permissions required for notifications and storage).
9. On first run, go to "Tasks" tab to add tasks.

Note: Ensure namespace is "MicroTracker" throughout.
