using Godot;
using System;

public partial class MusicPlayer : Node
{
	// Node reference for your music player
	private AudioStreamPlayer2D _audioPlayer; 

	// Scene Paths (must match your file system exactly)
	private const string MainMenuPath = "res://scenes/MainMenu.tscn"; 
	private const string LevelSelectPath = "res://scenes/level_select_menu.tscn"; 

	public override void _Ready()
	{
		// 1. Get the Audio Player node. (Must match the name in MusicPlayer.tscn)
		_audioPlayer = GetNode<AudioStreamPlayer2D>("AudioStreamPlayer2D"); 
		
		// 2. Connect to the SceneChanged signal.
		GetTree().Connect(SceneTree.SignalName.SceneChanged, new Callable(this, nameof(OnSceneChanged)));

		// Initial check: Runs the music check when the game first starts (when the Main Menu loads)
		CheckAndPlayMusic();
	}
	
	/// <summary>
	/// Called automatically when the scene is switched.
	/// </summary>
	private void OnSceneChanged()
	{
		CheckAndPlayMusic();
	}
	
	/// <summary>
	/// Checks the current scene path and controls the audio player.
	/// </summary>
	private void CheckAndPlayMusic()
	{
		// Check if the current scene is available (it might be null during transitions)
		if (GetTree().CurrentScene == null) return;
		
		// Get the path of the newly loaded scene
		string currentScenePath = GetTree().CurrentScene.SceneFilePath;
		
		// Check if the current scene is the Main Menu OR the Level Select
		if (currentScenePath == MainMenuPath || currentScenePath == LevelSelectPath)
		{
			if (!_audioPlayer.Playing)
			{
				_audioPlayer.Play();
				GD.Print("BGM: Playing in Menu/Select.");
			}
		}
		else
		{
			// If the scene is Level1, Level2, etc., stop the music
			if (_audioPlayer.Playing)
			{
				_audioPlayer.Stop();
				GD.Print("BGM: Stopped for Gameplay.");
			}
		}
	}
	
	/// <summary>
	/// Ensures cleanup happens when the game shuts down (NotificationWMCloseRequest and NotificationExit).
	/// </summary>
	public override void _Notification(int what)
	{
		// FIX: Using stable integer values (1006 = WMCloseRequest, 1005 = Exit) to bypass C# binding errors.
		if (what == 1006 || what == 1005)
		{
			if (GetTree().IsConnected(SceneTree.SignalName.SceneChanged, new Callable(this, nameof(OnSceneChanged))))
			{
				GetTree().Disconnect(SceneTree.SignalName.SceneChanged, new Callable(this, nameof(OnSceneChanged)));
			}
		}
	}
}
