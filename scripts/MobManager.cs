using System.Collections.Generic;
using System.Linq;
using Godot;
using Godot.Collections;

[GlobalClass]
public partial class MobManager : Node2D
{
    private readonly PackedScene _mobScene = GD.Load<PackedScene>("res://mobs/mob.tscn");
    private GameManager _gameManager;

    [Export] private MobData _protester;

    [Export] private MobData _fascist;

    [Export] private uint _fascistPackSize = 3;

    [Export] public Rect2I SpawnRect;

    private double _neutralSpawnTimer;
    private double _fascistSpawnTimer;

    private Node2D[] _spawnPoints;
    private Polygon2D[] _obstacles;
    public readonly Array<PlayerActionItem> PlacedItems = [];

    private Array<Mob> _currentMobs = [];
    private Array<Array<Mob>> _protesterClusters = [];

    private double _timeSinceLastClustering;
    private double _clusteringDistance = 100;
    private string _crowdSound;
    private bool _crowdUnderCharge;

    public IEnumerable<Mob> CurrentMobs => _currentMobs;
    public IEnumerable<Array<Mob>> ProtesterClusters => _protesterClusters;

    public Vector2 GetRandomSpawnPoint() => _spawnPoints[Utils.Rng.RandiRange(0, _spawnPoints.Length - 1)].GlobalPosition;

    public override void _Ready()
    {
        _spawnPoints = [.. GetNode("SpawnPoints").GetChildren().OfType<Node2D>()];
        _gameManager = GetNode<GameManager>("%GameManager");
        _obstacles = [.. GetNode("%Terrain").GetChildren().OfType<PolygonCollider>()];
        SpawnNeutralMobs();
    }

    public override void _Process(double delta)
    {
        _currentMobs = [.. _currentMobs.Where(IsInstanceValid)];
        UpdateCrowdAudio(delta);

        if (_gameManager.GamePhase == GamePhase.Setup)
            return;

        if (_gameManager.GamePhase == GamePhase.Protest)
        {
            _neutralSpawnTimer += delta;
            if (_neutralSpawnTimer >= GlobalState.Instance.DaySettings.NeutralSpawnPeriod)
            {
                _neutralSpawnTimer = 0;
                SpawnMob(_protester, GetRandomSpawnPoint());
            }
        }

        _fascistSpawnTimer += delta;
        if (_fascistSpawnTimer >= GlobalState.Instance.DaySettings.FascistSpawnPeriod)
        {
            _fascistSpawnTimer = 0;
            var spawnPoint = GetRandomSpawnPoint();
            for (var i = 0; i < _fascistPackSize; i++)
                SpawnMob(_fascist, spawnPoint);
        }

        // Apply scaling motivation penalty in phase 3
        if (_gameManager.GamePhase == GamePhase.Evening)
        {
            var penalty = delta * _gameManager.EveningPhaseCompletion();
            foreach (var mob in _currentMobs)
                mob.Motivation -= mob.MotivationLossRate * penalty;
        }
    }

    public override void _ExitTree()
    {
        SetCrowdSound(null);
    }

    private void UpdateCrowdAudio(double delta)
    {
        _timeSinceLastClustering += delta;
        if (_timeSinceLastClustering >= 1)
        {
            _timeSinceLastClustering = 0;
            UpdateClusters();
        }

        var cluster = _protesterClusters.MaxBy(group => group.Count);
        var center = Vector2.Zero;
        var count = 0;
        var underCharge = false;
        var inGas = false;
        if (cluster != null)
        {
            foreach (var mob in cluster)
            {
                if (!IsInstanceValid(mob) || mob.IsQueuedForDeletion() || !mob.IsProtesting)
                    continue;

                center += mob.GlobalPosition;
                count++;
                underCharge |= mob.ChargeThreatSeconds > 0;
                inGas |= mob.GasThreatSeconds > 0;
            }
        }

        if (count == 0)
        {
            SetCrowdSound(null);
            _crowdUnderCharge = false;
            return;
        }

        center /= count;
        if (underCharge && !_crowdUnderCharge)
            GameAudio.PlayAt(this, "SFX_Cops_Charging", center);
        _crowdUnderCharge = underCharge;

        var sound = underCharge || inGas ? "AMB_Protester_Panicking_LP" : "AMB_Protester_LP";
        SetCrowdSound(sound);
        GameAudio.FollowLoop(this, sound, center);
    }

    private void SetCrowdSound(string sound)
    {
        if (_crowdSound == sound)
            return;
        if (_crowdSound != null)
            GameAudio.Stop(this, _crowdSound);
        _crowdSound = sound;
    }

    private void UpdateClusters()
    {
        var protesters = _currentMobs.Where(m => m.IsProtesting).ToArray();
        var assignedProtesters = new HashSet<Mob>();

        _protesterClusters.Clear();

        foreach (var iterMob in protesters)
        {
            if (assignedProtesters.Contains(iterMob))
                continue;

            _protesterClusters.Add([iterMob]);
            var clusterIndex = _protesterClusters.Count - 1;
            assignedProtesters.Add(iterMob);

            var queue = new Queue<Mob>();
            queue.Enqueue(iterMob);

            while (queue.Count > 0)
            {
                var currentMob = queue.Dequeue();
                foreach (var testedMob in protesters)
                {
                    if (testedMob == currentMob || assignedProtesters.Contains(testedMob))
                        continue;

                    if (currentMob.GlobalPosition.DistanceSquaredTo(testedMob.GlobalPosition) < _clusteringDistance * _clusteringDistance)
                    {
                        _protesterClusters[clusterIndex].Add(testedMob);
                        assignedProtesters.Add(testedMob);
                        queue.Enqueue(testedMob);
                    }
                }
            }
        }
    }

    private void SpawnNeutralMobs()
    {
        for (var i = 0; i < GlobalState.Instance.DaySettings.NeutralCount; i++)
            SpawnMob(
                _protester,
                GetRandomPointInSpawnRect()
            );

        var fascistsSpawnPoint = GetRandomSpawnPoint();

        for (var i = 0; i < GlobalState.Instance.DaySettings.FascistCount; i++)
            SpawnMob(_fascist, fascistsSpawnPoint);
    }

    public Mob SpawnMob(MobData mobData, Vector2 spawnPosition, bool addToMobs = true)
    {
        var newMob = _mobScene.Instantiate<Mob>();
        newMob.MobManager = this;
        newMob.GlobalPosition = spawnPosition;
        AddChild(newMob);
        newMob.SetData(mobData);
        if (addToMobs)
            _currentMobs.Add(newMob);
        return newMob;
    }

    public void AddMob(Mob mob)
    {
        if (_currentMobs.Contains(mob))
            return;
        _currentMobs.Add(mob);
    }

    private Vector2 GetRandomPointInSpawnRect()
    {
        var point = new Vector2(
            Utils.Rng.RandfRange(SpawnRect.Position.X, SpawnRect.End.X),
            Utils.Rng.RandfRange(SpawnRect.Position.Y, SpawnRect.End.Y)
        );
        while (_obstacles.Any(polygon => Geometry2D.IsPointInPolygon(point - polygon.GlobalPosition, polygon.Polygon)))
        {
            point.X = Utils.Rng.RandfRange(SpawnRect.Position.X, SpawnRect.End.X);
            point.Y = Utils.Rng.RandfRange(SpawnRect.Position.Y, SpawnRect.End.Y);
        }

        return point;
    }
}
