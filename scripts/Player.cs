using Godot;
using System;
using System.Linq;

// --- State Enumeration (The Core Data Structure) ---
public enum PlayerState
{
	Idle,
	Run,
	Jump,
	Attack,
	Roll,
	Dead,
	SuperPunch,
	Hurt
}

public partial class Player : CharacterBody2D
{
	// --- Physics Constants ---
	private const float SPEED = 500.0f;			
	private const float JUMP_VELOCITY = -750.0f;	
	private const float JUMP_RELEASE_VELOCITY = -200.0f; 
	private const float FALL_MULTIPLIER = 2.0f;		
	private const float ROLL_DURATION = 0.5f;		
	private const float ROLL_DECELERATION = 2000.0f; 
	
	// --- New Constant for Delay ---
	private const float SCENE_TRANSITION_DELAY = 1.0f; // 1 second delay
	
	// --- Combo Variables (Attack 1 -> Attack 3) ---
	private double _lastWPressTime = 0.0;
	private const float DOUBLE_TAP_TIME = 1.0f; 
	private bool _isComboPending = false;
	
	// --- Super Punch Combo Variables ---
	private int _attackCounter = 0; 
	private const int SUPER_PUNCH_REQUIRED_HITS = 3; 
	private const int SUPER_PUNCH_DAMAGE = 15; 

	// Get the gravity from the project settings.
	private float Gravity;

	// --- Node References ---
	private AnimatedSprite2D _animatedSprite2D;
	private AnimationPlayer _animationPlayer;
	private Timer _rollTimer;
	private CollisionShape2D _mainCollisionShape;
	private Area2D _attackArea;
	private CollisionShape2D _attackCollisionShape;
	private ProgressBar _healthBar;
	private Area2D _hurtBox;
	private Camera2D _camera2D; 
	// --- New Node Reference for Delay ---
	private Timer _sceneTransitionTimer;

	// --- Health and Damage Variables (FIXED FOR SAVE MANAGER ACCESS) ---
	[Export] public int MaxHealth { get; set; } = 100;
	// IMPORTANT: Renamed CurrentHealth to Health to match Level1.cs access
	public int Health { get; private set; } 
	[Export] public int AttackDamage { get; set; } = 10;

	// --- FSM State Variable ---
	public PlayerState CurrentState { get; private set; } = PlayerState.Idle;
	
	// --- Single-Hit Flag (KEY for single-hit logic) ---
	private bool _attackHitDealt = false;
	
	// State storage for returning after Hurt/Damage animation
	private PlayerState _stateBeforeHurt = PlayerState.Idle;


	public override void _Ready()
	{
		// Initialize gravity
		Gravity = (float)ProjectSettings.GetSetting("physics/2d/default_gravity");
		
		// Initialize health
		Health = MaxHealth; // Use the corrected 'Health' property
		
		// Initialize node references
		_animatedSprite2D = GetNode<AnimatedSprite2D>("AnimatedSprite2D");
		_animationPlayer = GetNode<AnimationPlayer>("AnimationPlayer");
		_rollTimer = GetNode<Timer>("RollTimer");
		_mainCollisionShape = GetNode<CollisionShape2D>("CollisionShape2D");
		
		_attackArea = GetNode<Area2D>("AttackArea");
		_attackCollisionShape = _attackArea.GetNode<CollisionShape2D>("CollisionShape2D");
		
		_hurtBox = GetNode<Area2D>("HurtBox");
		
		_healthBar = GetNode<ProgressBar>("HealthBar");
		_healthBar.MaxValue = MaxHealth;
		_healthBar.Value = Health; // Use the corrected 'Health' property

		_camera2D = GetNode<Camera2D>("Camera2D");
		
		// --- Timer Initialization (Crucial for Delay) ---
		// Ensure you have a Timer node named "SceneTransitionTimer" in your Player scene.
		_sceneTransitionTimer = GetNode<Timer>("SceneTransitionTimer");
		_sceneTransitionTimer.Timeout += OnSceneTransitionTimerTimeout;
		
		// Connect signals
		_rollTimer.Timeout += OnRollTimerTimeout;
		_animationPlayer.AnimationFinished += _on_animation_player_animation_finished;
		_animatedSprite2D.AnimationFinished += _on_animated_sprite_2d_animation_finished;
		
		// Start in the initial state
		TransitionToState(PlayerState.Idle);
	}

	// Movement and state-based logic
	public override void _PhysicsProcess(double delta)
	{
		float fDelta = (float)delta;
		
		// 🚨 GUARD CLAUSE: If Dead, skip all input/movement logic
		if (CurrentState == PlayerState.Dead)
		{
			Velocity = Vector2.Zero; 
			MoveAndSlide();
			return;
		}
		
		Vector2 velocity = Velocity;

		// --- 1. Gravity Application ---
		if (!IsOnFloor())
		{
			velocity.Y += Gravity * fDelta;
			
			// Faster Falling
			if (velocity.Y > 0)
			{
				velocity.Y += Gravity * FALL_MULTIPLIER * fDelta;
			}
			
			// Jump Cutoff (Variable Height)
			if (CurrentState != PlayerState.Roll && Input.IsActionJustReleased("ui_accept") && velocity.Y < 0)
			{
				velocity.Y = JUMP_RELEASE_VELOCITY;
			}
		}

		// --- 2. State-Specific Physics Logic ---
		switch (CurrentState)
		{
			case PlayerState.Idle:
			case PlayerState.Run:
				HandleGroundMovement(ref velocity);
				if (!IsOnFloor())
				{
					TransitionToState(PlayerState.Jump);
				}
				break;
				
			case PlayerState.Jump:
				if (IsOnFloor())
				{
					if (Input.GetAxis("left", "right") != 0)
					{
						TransitionToState(PlayerState.Run);
					}
					else
					{
						TransitionToState(PlayerState.Idle);
					}
				}
				break;
				
			case PlayerState.Attack:
			case PlayerState.SuperPunch: 
				// Attack locks horizontal movement, but not vertical (if airborne)
				velocity.X = 0;
				break;
				
			case PlayerState.Roll:
				// Decelerate the roll momentum
				velocity.X = Mathf.MoveToward(velocity.X, 0, ROLL_DECELERATION * fDelta);
				velocity.Y = 0; // Lock to ground
				break;
			
			case PlayerState.Hurt:
				// Player is momentarily stunned.
				velocity.X = 0;
				break;
		}

		// --- 3. Apply Velocity and Move ---
		Velocity = velocity;
		MoveAndSlide();
	}

	// Input handling and immediate state transitions
	public override void _Process(double delta)
	{
		if (CurrentState == PlayerState.Dead || CurrentState == PlayerState.Hurt)
		{
			// Ignore all input while dead or hurt
			return;
		}
			
		// --- Attack Combo Input (Double 'W' press) ---
		if (Input.IsActionJustPressed("attack"))
		{
			double currentTime = Time.GetTicksUsec() / 1000000.0;

			// If the player is currently in the attack state and double-taps 'W'
			if (CurrentState == PlayerState.Attack && (currentTime - _lastWPressTime < DOUBLE_TAP_TIME))
			{
				_isComboPending = true;
				GD.Print("Combo input successful! Attack 3 pending.");
				_lastWPressTime = -1.0;
			}
			else
			{
				_lastWPressTime = currentTime;
			}
		}

		// Jump Input
		if (Input.IsActionJustPressed("ui_accept") && IsOnFloor() && (CurrentState == PlayerState.Idle || CurrentState == PlayerState.Run))
		{
			TransitionToState(PlayerState.Jump);
			return;
		}
		
		// Attack Input (Standard) - Check for Super Punch readiness
		if (Input.IsActionJustPressed("attack") && IsOnFloor() && (CurrentState == PlayerState.Idle || CurrentState == PlayerState.Run || CurrentState == PlayerState.Attack))
		{
			if (_attackCounter >= SUPER_PUNCH_REQUIRED_HITS)
			{
				TransitionToState(PlayerState.SuperPunch);
			}
			else if (CurrentState != PlayerState.Attack)
			{
				TransitionToState(PlayerState.Attack);
			}
			return;
		}
		
		// Roll Input
		if (Input.IsActionJustPressed("roll") && IsOnFloor() && (CurrentState == PlayerState.Idle || CurrentState == PlayerState.Run || CurrentState == PlayerState.Attack))
		{
			TransitionToState(PlayerState.Roll);
			return;
		}
	}

	// --------------------------------------------------------------------------------
	// 						FSM METHODS
	// --------------------------------------------------------------------------------

	private void TransitionToState(PlayerState newState)
	{
		if (CurrentState == newState)
		{
			return;
		}

		PlayerState oldState = CurrentState;
		
		// --- State Exit/Cleanup Logic ---
		switch (CurrentState)
		{
			case PlayerState.Roll:
				_rollTimer.Stop();
				break;
			case PlayerState.Attack:
			case PlayerState.SuperPunch:
				_attackCollisionShape.Disabled = true;
				_isComboPending = false;
				break;
			case PlayerState.Hurt:
				_animatedSprite2D.Stop();
				break;
		}
		
		CurrentState = newState;

		// --- State Entry/Setup Logic ---
		switch (newState)
		{
			case PlayerState.Idle:
				_animatedSprite2D.Play("idle");
				break;
			
			case PlayerState.Run:
				_animatedSprite2D.Play("run");
				break;
				
			case PlayerState.Jump:
				if (oldState != PlayerState.Hurt)
				{
					Velocity = new Vector2(Velocity.X, JUMP_VELOCITY);
				}
				_animatedSprite2D.Play("jump");
				break;
			
			case PlayerState.Attack:
				_animationPlayer.Play("attack 1");
				_attackCollisionShape.Disabled = false;
				_attackHitDealt = false;
				break;
				
			case PlayerState.SuperPunch: 
				GD.Print("!!! SUPER PUNCH ACTIVATED !!!");
				_animationPlayer.Play("super punch"); 
				_attackCollisionShape.Disabled = false;
				_attackHitDealt = false;
				_attackCounter = 0; // RESET COUNTER ONLY WHEN SUPER PUNCH IS USED
				break;
				
			case PlayerState.Roll:
				_animatedSprite2D.Play("roll");
				
				int rollDirection = _animatedSprite2D.FlipH == true ? -1 : 1;
				Velocity = new Vector2(rollDirection * SPEED * 2.0f, 0);
				
				_rollTimer.WaitTime = ROLL_DURATION;
				_rollTimer.Start();
				break;
			
			case PlayerState.Hurt: 
				_stateBeforeHurt = oldState;
				
				if (oldState == PlayerState.Attack || oldState == PlayerState.SuperPunch)
				{
					_attackCollisionShape.Disabled = true;
					_isComboPending = false;
					_attackHitDealt = false;
				}
				
				_animatedSprite2D.Play("hit"); // Play the hurt animation
				break;
				
			case PlayerState.Dead:
				DieLogic();
				break;
		}
	}

	private void HandleGroundMovement(ref Vector2 velocity)
	{
		float direction = Input.GetAxis("left", "right");
		
		if (direction != 0)
		{
			velocity.X = direction * SPEED;
			bool flipH = (direction < 0);
			_animatedSprite2D.FlipH = flipH;
			_attackArea.Scale = new Vector2(flipH ? -1 : 1, _attackArea.Scale.Y);
			
			if (CurrentState != PlayerState.Run)
			{
				TransitionToState(PlayerState.Run);
			}
		}
		else
		{
			velocity.X = 0;
			
			if (CurrentState != PlayerState.Idle)
			{
				TransitionToState(PlayerState.Idle);
			}
		}
	}

	// --------------------------------------------------------------------------------
	// 						SIGNAL AND COMBAT HANDLERS (FIXED)
	// --------------------------------------------------------------------------------

	private void OnRollTimerTimeout()
	{
		float direction = Input.GetAxis("left", "right");
		TransitionToState(direction != 0 ? PlayerState.Run : PlayerState.Idle);
	}

	/// <summary>
	/// FIXED: Handles the flow of attack chains and ensures proper cleanup after attacks.
	/// </summary>
	public void _on_animation_player_animation_finished(StringName animName)
	{
		// --- Global Cleanup for Attack/Punch Finish ---
		if (CurrentState == PlayerState.Attack || CurrentState == PlayerState.SuperPunch)
		{
			// Reset attack elements after any attack animation ends
			_attackCollisionShape.Disabled = true;
			_isComboPending = false;
		}
		
		// 1. Handle Combo Chain: If attack 1 finished AND a combo input was detected
		if (animName == "attack 1" && CurrentState == PlayerState.Attack && _isComboPending)
		{
			// Chain to attack 3 (Combo)
			_animationPlayer.Play("attack 3");
			_isComboPending = false; // Combo attempt consumed
			
			// Re-enable hit area for attack 3 and reset hit flag
			_attackCollisionShape.Disabled = false;
			_attackHitDealt = false;
			
			// DO NOT transition state, stay in Attack until attack 3 finishes
			return; 
		}
		
		// 2. Handle standard attack finish (including attack 1, attack 3, and super_punch finish)
		// This executes IF no combo was pending, or if it was the final animation in a chain/Super Punch.
		if (animName == "attack 1" || animName == "attack 3" || animName == "super punch")
		{
			// Transition back to the appropriate movement state
			if (IsOnFloor())
			{
				float direction = Input.GetAxis("left", "right");
				TransitionToState(direction != 0 ? PlayerState.Run : PlayerState.Idle);
			}
			else
			{
				TransitionToState(PlayerState.Jump);
			}
		}
	}
	
	/// <summary>
	/// This handles the completion of the `hurt` AnimatedSprite2D animation.
	/// </summary>
	public void _on_animated_sprite_2d_animation_finished()
	{
		if (CurrentState == PlayerState.Hurt)
		{
			// Check if the player is grounded or airborne to decide the next state
			if (IsOnFloor())
			{
				float direction = Input.GetAxis("left", "right");
				TransitionToState(direction != 0 ? PlayerState.Run : PlayerState.Idle);
			}
			else
			{
				// If airborne, return to the Jump state
				TransitionToState(PlayerState.Jump);
			}
		}
	}

	public void _on_hurt_box_area_entered(Area2D area)
	{
		// Player cannot be hurt if dead, rolling (invulnerable), or already in the Hurt state.
		if (CurrentState == PlayerState.Dead || CurrentState == PlayerState.Roll || CurrentState == PlayerState.Hurt)
		{
			return;
		}

		if (area.IsInGroup("EnemyAttack"))
		{
			if (area.HasMethod("GetAttackDamage"))
			{
				var damageVariant = area.Call("GetAttackDamage");
				int damage = damageVariant.AsInt32();
				TakeDamage(damage);
			}
			else
			{
				TakeDamage(5);
			}
		}
	}
	
	/// <summary>
	/// Provides the player's attack damage value AND consumes the hit (single-hit logic).
	/// </summary>
	public int GetAttackDamage(bool consumeHit = true)
	{
		// If hit was already dealt, return 0 damage.
		if (_attackHitDealt && consumeHit)
		{
			return 0;
		}

		// Determine damage based on state
		int damage = 0;
		if (CurrentState == PlayerState.SuperPunch)
		{
			damage = SUPER_PUNCH_DAMAGE;
		}
		else if (CurrentState == PlayerState.Attack)
		{
			damage = AttackDamage;
		}
		
		// Only proceed if it's a valid attack state
		if (damage > 0)
		{
			if (consumeHit)
			{
				_attackHitDealt = true; // Mark hit as dealt for single-hit logic
				
				// --- COMBO COUNTER INCREMENT ---
				if (CurrentState == PlayerState.Attack)
				{
					_attackCounter++;
					GD.Print($"Successful Attack! Combo Counter: {_attackCounter}/{SUPER_PUNCH_REQUIRED_HITS}");
					if (_attackCounter >= SUPER_PUNCH_REQUIRED_HITS)
					{
						GD.Print("Super Punch ready!");
					}
				}
			}
			return damage;
		}
		
		return 0; // Not attacking or already hit
	}
	
	public void TakeDamage(int damageAmount)
	{
		// Prevent taking damage if dead, rolling (invulnerable), or already hurt.
		if (CurrentState == PlayerState.Dead || CurrentState == PlayerState.Roll || CurrentState == PlayerState.Hurt)
		{
			return;
		}

		Health -= damageAmount; // Use the corrected 'Health' property
		GD.Print($"Player took {damageAmount} damage. Health remaining: {Health}");

		UpdateHealthBar();
		
		if (Health <= 0)
		{
			TransitionToState(PlayerState.Dead);
		}
		else
		{
			TransitionToState(PlayerState.Hurt);
		}
	}
	
	private void UpdateHealthBar()
	{
		_healthBar.Value = Mathf.Lerp(_healthBar.Value, Health, 0.5); // Use the corrected 'Health' property
	}

	/// <summary>
	/// Handles the player's death sequence, setting up the scene transition delay.
	/// </summary>
	private void DieLogic()
	{
		_mainCollisionShape.Disabled = true;
		_healthBar.Value = 0;
		_animatedSprite2D.Play("dead");
		
		GD.Print("Player has died. Starting 1-second delay for Defeated Scene transition.");
		
		// 1. Set the Timer and start the countdown
		_sceneTransitionTimer.WaitTime = SCENE_TRANSITION_DELAY;
		_sceneTransitionTimer.Start();
	}
	
	/// <summary>
	/// Executes the defeated scene transition after the delay.
	/// </summary>
	private void OnSceneTransitionTimerTimeout()
	{
		GD.Print("Delay finished. Transitioning to Defeated Scene.");
		
		// --- DEFEAT CONDITION: SCENE TRANSITION ---
		// IMPORTANT: Use the path you provided ("res://Defeated.tscn")
		Error err = GetTree().ChangeSceneToFile("res://scenes/Defeated.tscn");
		
		if (err != Error.Ok)
		{
			GD.PrintErr($"Failed to change scene to Defeated Screen. Error: {err}");
		}
	}
}
