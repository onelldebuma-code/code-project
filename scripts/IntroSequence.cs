using Godot;
using System.Collections.Generic;
using System.Threading.Tasks;

public partial class IntroSequence : Node2D
{
	// These properties MUST be linked in the Inspector via drag-and-drop.
	[Export] public AnimationPlayer AnimPlayer { get; set; }
	[Export] public ColorRect Screen1 { get; set; } // e.g., Link to 'ColorRect3'
	[Export] public ColorRect Screen2 { get; set; } // e.g., Link to 'ColorRect2'
	[Export] public ColorRect Screen3 { get; set; } // e.g., Link to 'ColorRect1'

	// Ensure these constants match the exact names of your animations in the AnimationPlayer
	private const string ANIM_FADE_IN = "FadeIn";
	private const string ANIM_FADE_OUT = "FadeOut";
	private const string ANIM_HOLD = "Hold";
	
	private List<ColorRect> _splashScreens;
	// !!! VERIFY THIS PATH !!!
	private const string MAIN_MENU_PATH = "res://scenes/MainMenu.tscn"; 

	public override void _Ready()
	{
		// 1. Initialize the list in the order you want them to appear
		// This order determines the sequence: Screen1 -> Screen2 -> Screen3
		_splashScreens = new List<ColorRect> { Screen1, Screen2, Screen3 };
		
		// Hide all screens initially. Only the active screen should be visible.
		foreach (var screen in _splashScreens)
		{
			if (screen != null)
			{
				// Ensure modulation starts at opaque white for all screens for a correct fade
				screen.Modulate = new Color(1, 1, 1, 1);
				screen.Visible = false;
			}
		}

		// 2. Start the sequence logic
		StartSequence();
	}
	
	private async void StartSequence()
	{
		// Check if the AnimationPlayer is linked before starting
		if (AnimPlayer == null)
		{
			GD.PrintErr("Error: AnimationPlayer is not linked in the Inspector!");
			return;
		}

		// Loop through each splash screen
		foreach (var screen in _splashScreens)
		{
			if (screen == null)
			{
				GD.PrintErr("Error: A ColorRect screen is not linked in the Inspector!");
				continue;
			}
			await PlaySplashScreen(screen);
		}

		// 3. Once all screens are done, transition to the Main Menu
		GD.Print("Splash Sequence Finished. Changing Scene...");
		GetTree().ChangeSceneToFile(MAIN_MENU_PATH);
	}

	private async Task PlaySplashScreen(ColorRect screen)
	{
		// The screen must be visible for the animation to affect it
		screen.Visible = true;
		
		// Attempt to get the animation resources.
		Animation fadeInAnim = AnimPlayer.GetAnimation(ANIM_FADE_IN);
		Animation fadeOutAnim = AnimPlayer.GetAnimation(ANIM_FADE_OUT);
		
		if (fadeInAnim == null || fadeOutAnim == null)
		{
			GD.PrintErr($"Error: One or more fade animations not found in AnimationPlayer!");
			return;
		}

		// Get the ABSOLUTE path of the current screen
		NodePath newScreenPath = screen.GetPath();

		// --- CRITICAL FIX: Retargeting to the full property path ---
		// Create the full path string, explicitly targeting the :modulate property.
		NodePath fullModulatePath = newScreenPath.ToString() + ":modulate";

		// Retarget the FadeIn animation's tracks
		for (int i = 0; i < fadeInAnim.GetTrackCount(); i++)
		{
			// This forces the AnimationPlayer to animate the :modulate property
			// on the current screen's absolute path, overcoming the complex/ghost tracks.
			fadeInAnim.TrackSetPath(i, fullModulatePath);
		}
		
		// Retarget the FadeOut animation's tracks
		for (int i = 0; i < fadeOutAnim.GetTrackCount(); i++)
		{
			fadeOutAnim.TrackSetPath(i, fullModulatePath);
		}
		// --- END FIX ---


		// 1. Fade In
		AnimPlayer.Play(ANIM_FADE_IN);
		await ToSignal(AnimPlayer, AnimationPlayer.SignalName.AnimationFinished);

		// 2. Hold
		AnimPlayer.Play(ANIM_HOLD);
		await ToSignal(AnimPlayer, AnimationPlayer.SignalName.AnimationFinished);

		// 3. Fade Out
		AnimPlayer.Play(ANIM_FADE_OUT);
		await ToSignal(AnimPlayer, AnimationPlayer.SignalName.AnimationFinished);

		// Hide the screen completely after it fades out, ready for the next one
		screen.Visible = false;
		GD.Print($"Finished animation for: {screen.Name}");
	}
}
