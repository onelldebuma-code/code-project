using Godot; 
using System;

/// <summary>
/// Controls the logic for the "Defeated" screen, handling navigation.
/// Attach this script to your Defeated UI Panel (which should be a Control node or similar).
/// </summary>
public partial class Defeated : CanvasLayer
{
	// *** IMPORTANT: You must update this path to point to the .tscn file of your actual Level! ***
	// Based on your file system view, this might be Level1.tscn, Level2.tscn, etc.
	// Replace "res://Scenes/level1.tscn" with the exact path to the level you want to restart.
	private const string CurrentLevelPath = "res://Levels/level1.tscn"; // Example placeholder

	// --- Public methods to be linked to UI Button signals (e.g., "pressed") ---

	public void OnHomeButtonPressed()
	{
		GD.Print("HOME Button Pressed: Loading Main Menu Scene...");
		if (GetTree() != null)
		{
			// The call to ChangeSceneToFile automatically cleans up the current scene tree 
			// (which includes this Defeated node) before loading the new scene.
			GetTree().ChangeSceneToFile("res://scenes/MainMenu.tscn");
		}
		else
		{
			GD.PrintErr("Error: Cannot access SceneTree to change scene.");
		}
	}

	/// <summary>
	/// Action for the RETRY button. Loads the specified level scene explicitly.
	/// FIX: Removed QueueFree() to prevent conflicting cleanup/deletion. 
	/// ChangeSceneToFile will now handle the entire scene change process.
	/// </summary>
	public void OnRetryButtonPressed()
	{
		GD.Print($"RETRY Button Pressed: Loading level scene from path: {CurrentLevelPath}");
		
		if (GetTree() != null)
		{
			// Removed QueueFree(). We rely on ChangeSceneToFile to clean up the current scene (level + overlay)
			// before loading the new level. This is the safest way to restart.
			
			// Load the actual level scene explicitly to restart the gameplay.
			GetTree().ChangeSceneToFile(CurrentLevelPath);
		}
		else
		{
			GD.PrintErr("Error: Cannot access SceneTree to reload scene.");
		}
	}

	public void OnBackButtonPressed()
	{
		GD.Print("BACK Button Pressed: Loading Level Select Scene...");
		if (GetTree() != null)
		{
			// The call to ChangeSceneToFile automatically cleans up the current scene tree 
			// (which includes this Defeated node) before loading the new scene.
			GetTree().ChangeSceneToFile("res://scenes/level_select_menu.tscn");
		}
		else
		{
			GD.PrintErr("Error: Cannot access SceneTree to change scene.");
		}
	}
}
