using Godot;
using System;
using System.Collections.Generic;

public partial class LevelSelectMenu : Control 
{
// Structure to hold references for each level's scattered nodes.
private struct LevelNodes
{
	public Button Button;
	public Control CompletedIndicator; 
	public Control LockedIndicator;    
	public Label NameLabel;           
	public string LevelScenePath;
}

private LevelNodes[] _levels;

// --- Configuration ---
private const int TotalLevels = 4; 
private const string ScenePathPrefix = "res://Levels/level"; 
private const string MainMenuPath = "res://scenes/MainMenu.tscn"; 

public override void _Ready()
{
	_levels = new LevelNodes[TotalLevels];

	// --- Connect the Back Button ---
	var backButton = GetNodeOrNull<Button>("Back");
	if (backButton != null)
	{
		backButton.Pressed += OnBackButtonPressed;
	}

	// 1. Node Path Mapping 
	var levelNodePaths = new List<(string LabelName, string ButtonName, string CompletedName, string LockedName)>
	{
		// Level 1: (NOVA)
		("Label2", "Button", "lvl1_completed", "lvl1_locked"), 
		// Level 2: (AXEL)
		("Label3", "Button2", "lvl2_completed", "lvl2_locked"),
		// Level 3: (IRIS)
		("Label4", "Button3", "lvl3_completed", "lvl3_locked"),
		// Level 4: (ZERO/BOSS)
		("Label5", "Button4", "lvl4_completed", "lvl4_locked") 
	};

	// 2. Gather node references and connect signals
	for (int i = 0; i < TotalLevels; i++)
	{
		var paths = levelNodePaths[i];
		int currentLevelNumber = i + 1;

		try
		{
			// Fetch nodes 
			Label nameLabel = GetNode<Label>(paths.LabelName);
			Button levelButton = GetNode<Button>(paths.ButtonName); 
			Control completed = GetNode<Control>(paths.CompletedName);
			Control locked = GetNode<Control>(paths.LockedName);

			string levelPath = $"{ScenePathPrefix}{currentLevelNumber}.tscn";

			_levels[i] = new LevelNodes
			{
				Button = levelButton,
				CompletedIndicator = completed,
				LockedIndicator = locked,
				NameLabel = nameLabel,
				LevelScenePath = levelPath
			};

			levelButton.Pressed += () => OnLevelButtonPressed(currentLevelNumber);
		}
		catch (Exception e)
		{
			GD.PrintErr($"SETUP ERROR: Node failed for Level {currentLevelNumber}. Error: {e.Message}");
			if (GetNodeOrNull<Button>(paths.ButtonName) != null)
			{
				GetNode<Button>(paths.ButtonName).Disabled = true;
			}
		}
	}

	// 3. Update the visual state using loaded progress
	UpdateLevelVisuals();
}

/// <summary>
/// Updates the visibility of the Completed / Locked indicators using saved game data.
/// </summary>
private void UpdateLevelVisuals()
{
	// HUL will be 2 after Lvl 1 is beaten. Math.Max(1, HUL) guarantees HUL is never less than 1.
	int highestUnlockedLevel = GetHighestUnlockedLevel(); 
	bool[] completedStatus = GetLevelCompletionStatus();  
	
	GD.Print($"!!! DEBUG FINAL CHECK: Highest Playable Level is {highestUnlockedLevel} !!!");

	for (int i = 0; i < TotalLevels; i++)
	{
		LevelNodes level = _levels[i];
		int currentLevelNumber = i + 1;

		if (level.Button == null) continue;

		// CRITICAL FIX: The level is playable if its number is <= the highest unlocked level.
		// If HUL is 2, Level 1 (1<=2) and Level 2 (2<=2) are PLAYABLE.
		bool isPlayable = currentLevelNumber <= highestUnlockedLevel; 

		if (!isPlayable) 
		{
			// State: LOCKED 
			level.Button.Disabled = true;
			level.CompletedIndicator.Visible = false; 
			level.LockedIndicator.Visible = true;  
		}
		else
		{
			// State: UNLOCKED (Playable)
			level.Button.Disabled = false; // <-- This ensures Level 1 remains UNLOCKED.
			level.LockedIndicator.Visible = false; 

			// The Completed indicator is ONLY visible if the 'isCompleted' flag is true.
			level.CompletedIndicator.Visible = completedStatus[i];
		}
	}
}

/// <summary>
/// Loads the selected level scene when the button is pressed.
/// </summary>
private void OnLevelButtonPressed(int levelNumber)
{
	LevelNodes level = _levels[levelNumber - 1]; 

	if (level.Button.Disabled) return; 

	if (ResourceLoader.Exists(level.LevelScenePath))
	{
		GetTree().ChangeSceneToFile(level.LevelScenePath);
	}
	else
	{
		GD.PrintErr($"FATAL ERROR: Level scene not found at path: {level.LevelScenePath}");
	}
}

// --- BACK BUTTON FUNCTIONALITY ---
private void OnBackButtonPressed()
{
	if (ResourceLoader.Exists(MainMenuPath))
	{
		GetTree().CallDeferred(SceneTree.MethodName.ChangeSceneToFile, MainMenuPath);
	}
	else
	{
		GD.PrintErr($"CRITICAL ERROR: Main Menu scene not found at path: {MainMenuPath}.");
	}
}

// ------------------------------------------------------------------
// --- INTEGRATED SAVE/LOAD METHODS 
// ------------------------------------------------------------------

private int GetHighestUnlockedLevel()
{
	// CRITICAL FIX: Math.Max(1, ...) ensures Level 1 is always unlocked (HUL >= 1).
	return Math.Max(1, SaveManager.CurrentGameData.HighestUnlockedLevel); 
}

private bool[] GetLevelCompletionStatus()
{
	return SaveManager.CurrentGameData.CompletedStatus; 
}
}
