using Godot;
using Godot.Collections;

[GlobalClass]
public partial class Mob : RigidBody2D
{
    private Node2D _spriteRoot;
    private readonly Array<Sprite2D> _sprites = [];
    private readonly Array<Sprite2D> _modulatedSprites = [];
    private NavigationAgent2D _agent;

    public MobManager MobManager;
    private GameManager _gameManager;

    public double Motivation;

    private double _motivationThreshold;
    private double _motivationSwitchTimer;
    private double _movementBobCounter;
    private double _health;
    private double _healthFlashCounter;

    public double MotivationGainRate { get; private set; }
    public double MotivationLossRate { get; private set; }

    public bool IsProtesting { get; private set; }
    public double ChargeThreatSeconds { get; private set; }
    public double GasThreatSeconds { get; private set; }

    public void MarkChargeThreat() => ChargeThreatSeconds = 2;
    public void MarkGasThreat() => GasThreatSeconds = 2;

    [Export] public MobData Data { get; private set; }

    public void Heal(double amount) => _health = Mathf.Clamp(_health + amount, 0, Data.MaxHealth);
    public void Damage(double amount) => _health = Mathf.Clamp(_health - amount, 0, Data.MaxHealth);

    // Called when the node enters the scene tree for the first time.
    public override void _Ready()
    {
        _agent = GetNode<NavigationAgent2D>("NavigationAgent2D");
        _gameManager = GetNode<GameManager>("/root/Main/GameManager");
        Freeze = true;
    }

    public void SetData(MobData data)
    {
        if (data == null)
        {
            GD.PrintErr("SetData: data is null");
            return;
        }

        Data = data.DuplicateDeep() as MobData;
        if (Data == null)
        {
            GD.PrintErr("SetData: data duplication failed");
            return;
        }

        Data.Strategy.Initialize(this);

        _health = Data.MaxHealth;

        _motivationThreshold = Utils.Rng.RandfRange(Data.MotivationThresholdMinMax.X, Data.MotivationThresholdMinMax.Y);
        MotivationGainRate = Utils.Rng.RandfRange(Data.MotivationGainRateMinMax.X, Data.MotivationGainRateMinMax.Y);
        MotivationLossRate = Utils.Rng.RandfRange(Data.MotivationLossRateMinMax.X, Data.MotivationLossRateMinMax.Y);

        IsProtesting = Motivation > _motivationThreshold;

        _spriteRoot = new Node2D();
        AddChild(_spriteRoot);
        foreach (var layer in Data.Layers)
        {
            var newSprite = new Sprite2D();
            newSprite.Texture = layer.SpriteVariants[Utils.Rng.RandiRange(0, layer.SpriteVariants.Length - 1)];
            newSprite.Scale = new Vector2(layer.Scale, layer.Scale);
            newSprite.Position = layer.Offset;
            newSprite.YSortEnabled = true;
            (layer.ModulateColor ? _modulatedSprites : _sprites).Add(newSprite);
            _spriteRoot.AddChild(newSprite);
        }
    }

    public override void _Process(double delta)
    {
        if (Data == null)
            return;

        ChargeThreatSeconds = Mathf.Max(0, ChargeThreatSeconds - delta);
        GasThreatSeconds = Mathf.Max(0, GasThreatSeconds - delta);

        foreach (var sprite in _modulatedSprites)
            sprite.Modulate = Color.FromHsv(
                0,
                (float)(IsProtesting ? Motivation : Motivation / 2f),
                1
            );
        _spriteRoot.GlobalRotation = .15f * (float)Mathf.Cos(_movementBobCounter);

        var healthFraction = _health / Data.MaxHealth;
        var flashIntensity = 1 - healthFraction * healthFraction;
        _healthFlashCounter += 10 * flashIntensity * delta;

        var saturation = (float)(flashIntensity * (1 + Mathf.Cos(_healthFlashCounter)) / 2);

        foreach (var sprite in _sprites)
            sprite.Modulate = Color.FromHsv(
                0,
                saturation,
                1
            );


        if (_health <= 0)
            QueueFree();
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Data == null || _gameManager.GamePhase == GamePhase.Setup || GetParent() is PlayerActionMobSpawner)
            return;

        Freeze = false;

        var dest = Data.Strategy.Tick(delta);
        Motivation = Mathf.Clamp(Motivation, 0, 1);
        SetCollisionMaskValue(2, !IsProtesting);
        _agent.NavigationLayers = IsProtesting || Data.Faction == Faction.Fascist ? 1u : 2u;

        if (IsProtesting ? Motivation < _motivationThreshold : Motivation > _motivationThreshold)
        {
            _motivationSwitchTimer += delta;
            if (_motivationSwitchTimer >= Data.SecondsToSwitchMotivation)
                IsProtesting = !IsProtesting;
        }
        else
        {
            _motivationSwitchTimer = 0;
        }

        if (dest.HasValue)
            _agent.TargetPosition = dest.Value;
    }

    public override void _IntegrateForces(PhysicsDirectBodyState2D state)
    {
        if (Data == null)
            return;
        if (_agent.IsNavigationFinished())
            return;

        var nextPosition = _agent.GetNextPathPosition();
        var direction = (nextPosition - GlobalPosition).Normalized();

        ApplyCentralForce(direction * Data.MoveForce);
        var maxSpeed = Data.GetMaxSpeed(_gameManager.GamePhase);
        if (state.LinearVelocity.LengthSquared() > maxSpeed * maxSpeed)
            state.LinearVelocity = state.LinearVelocity.Normalized() * maxSpeed;

        _movementBobCounter += LinearVelocity.LengthSquared() / 1000 * state.Step;

        if (state.LinearVelocity.X < -8)
            _spriteRoot.Scale = new Vector2(-1, 1);
        else if (state.LinearVelocity.X > 8)
            _spriteRoot.Scale = new Vector2(1, 1);
    }

    public void ForceProtesting(double motivation)
    {
        IsProtesting = true;
        Motivation = motivation;
        _motivationSwitchTimer = 0;
    }
}
