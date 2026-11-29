using Godot;

[GlobalClass]
public abstract partial class MobStrategy : Resource
{
    protected Mob Mob { get; private set; }

    public void Initialize(Mob mob)
    {
        Mob = mob;
        Init();
    }

    public virtual void Init()
    {
    }

    public abstract Vector2? Tick(double delta);
}