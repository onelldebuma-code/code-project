using Godot;
using System;

public partial class VictoryScreen : CanvasLayer
{
	// ----------------------------------------------------------------------
	// --- SCENE PATHS --- (Ensured to be correct based on Defeated.cs and log)
	// ----------------------------------------------------------------------
	private const string MainMenuPath = "res://scenes/MainMenu.tscn"; 
	private const string LevelSelectMenuPath = "res://scenes/level_select_menu.tscn"; 
	
	// ----------------------------------------------------------------------
	
	// --- Node References ---
	private Button _homeButton;
	private Button _retryButton;
	private Button _backButton;
	private Button _continueButton;
	
	private string _currentLevelPath; // Path for the RETRY Button
	private string _nextLevelPath;    // Path for the CONTINUE Button

	public override void _Ready()
	{
		// 1. Get Node References
		_homeButton = GetNode<Button>("Panel/ButtonContainer/HomeButton");
		_retryButton = GetNode<Button>("Panel/ButtonContainer/RetryButton");
		_backButton = GetNode<Button>("Panel/ButtonContainer/BackButton");
		_continueButton = GetNode<Button>("Panel/ButtonContainer/ContinueButton");
		
		// 2. Connect Button Signals
		_homeButton.Pressed += OnHomeButtonPressed;
		_retryButton.Pressed += OnRetryButtonPressed;
		_backButton.Pressed += OnBackButtonPressed;
		_continueButton.Pressed += OnContinueButtonPressed;
	}

	/// <summary>
	/// Initializes the victory screen (requires 3 arguments for the Retry button fix).
	/// </summary>
	public void DisplayVictory(int score, string currentLevelPath, string nextLevelPath)
	{
		GD.Print($"Victory! Next Level Path received: {nextLevelPath}");
		
		_currentLevelPath = currentLevelPath; 
		_nextLevelPath = nextLevelPath;
		
		var panel = GetNodeOrNull<Control>("Panel");
		if (panel != null) panel.Visible = true;
		
		if (string.IsNullOrEmpty(_nextLevelPath))
		{
			_continueButton.Text = "FINISH";
		}
		else
		{
			_continueButton.Text = "CONTINUE";
			_continueButton.Disabled = false;
		}
	}
	
	private void OnHomeButtonPressed() 
	{
		GD.Print("HOME Button Pressed: Loading Main Menu Scene...");
		ChangeScene(MainMenuPath);
	}
	
	private void OnRetryButtonPressed()
	{
		GD.Print($"Retry Button Pressed: Reloading current level from: {_currentLevelPath}");
		ChangeScene(_currentLevelPath); 
	}
	
	private void OnBackButtonPressed()
	{
		GD.Print("BACK Button Pressed: Loading Level Select Scene...");
		ChangeScene(LevelSelectMenuPath);
	}

	private void OnContinueButtonPressed()
	{
		if (string.IsNullOrEmpty(_nextLevelPath))
		{
			GD.Print("Continue Pressed (FINISH): Transitioning to Level Select.");
			ChangeScene(LevelSelectMenuPath);
		}
		else
		{
			GD.Print($"Continue Pressed: Attempting transition to next level: {_nextLevelPath}");
			ChangeScene(_nextLevelPath);
		}
	}

	/// <summary>
	/// Handles the scene change with mandatory cleanup (QueueFree).
	/// </summary>
	private void ChangeScene(string path)
	{
		if (GetTree() == null)
		{
			GD.PrintErr("Error: Cannot access SceneTree to change scene.");
			return;
		}
		
		GD.Print($"Attempting scene change to: {path}");
		
		// CRITICAL FIX: Schedule this VictoryScreen node for deletion immediately.
		QueueFree(); 

		var error = GetTree().ChangeSceneToFile(path);
		
		if (error != Error.Ok)
		{
			GD.PrintErr($"FATAL SCENE ERROR: Failed to change scene to {path}. Error code: {error}. Falling back to Level Select.");
			// Since we already called QueueFree(), we just load the fallback scene.
			GetTree().ChangeSceneToFile(LevelSelectMenuPath); 
		}
	}
}
