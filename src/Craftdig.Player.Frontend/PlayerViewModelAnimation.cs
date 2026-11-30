namespace Craftdig;

[Player]
public class PlayerViewModelAnimation(WorldTick tick, PlayerEnt ent)
{
    private const double PrimaryDuration = 0.3;
    private const double SecondaryDuration = 0.3;
    private const double EquipHalfDuration = 0.15;
    private const double BobHalfLife = 0.08;
    private const double LookHalfLife = 0.065;
    private const double CrouchHalfLife = 0.06;
    private const double StridePhase = 0.6 * Math.PI;
    private const float EquipDropDistance = 0.6f;

    private static readonly Vec3 ArmSwingPivot = (0.64f, -0.6f, -0.72f);
    private static readonly Vec2 SwingPivotDelta = (
        ArmSwingPivot.X - PlayerViewModelMesher.ArmShoulderRest.X,
        ArmSwingPivot.Z - PlayerViewModelMesher.ArmShoulderRest.Z);

    private AnimState state = new()
    {
        PrimaryTime = PrimaryDuration,
        SecondaryTime = SecondaryDuration
    };

    public Ent DisplayedItem => state.DisplayedItem;
    public PlayerViewModelPose Pose => state.Pose;
    public float BobPhase => (float)state.BobPhase;
    public float BobStrength => (float)state.BobStrength;

    public void Primary() => state.PrimaryTime = 0;
    public void Secondary() => state.SecondaryTime = 0;

    public void Look(Vec2 delta)
    {
        state.Look += delta * 0.0015f;
        state.Look.X = Math.Clamp(state.Look.X, -0.12f, 0.12f);
        state.Look.Y = Math.Clamp(state.Look.Y, -0.10f, 0.10f);
    }

    public void Update(double delta)
    {
        state.Elapsed += delta;
        state.PrimaryTime = Math.Min(state.PrimaryTime + delta, PrimaryDuration);
        state.SecondaryTime = Math.Min(state.SecondaryTime + delta, SecondaryDuration);

        UpdateItem(delta);
        UpdateMovement(delta);

        float lookDecay = (float)Math.Pow(0.5, delta / LookHalfLife);
        state.Look *= lookDecay;
        state.Crouch = Approach(state.Crouch, ent.IsCrouching ? 1 : 0, delta, CrouchHalfLife);

        state.Pose = ComputePose();
    }

    private void UpdateItem(double delta)
    {
        var item = Slots.Read(ent.HotBarSlots, ent.HotBarIndex).Item;

        if (!state.Initialized)
        {
            state.DisplayedItem = item;
            state.PendingItem = item;
            state.Initialized = true;
        }
        else if (item != state.PendingItem)
        {
            state.PendingItem = item;
            state.EquipLowering = true;
        }

        double step = delta / EquipHalfDuration;

        if (state.EquipLowering)
        {
            state.Equip = Math.Min(state.Equip + step, 1);

            if (state.Equip >= 1)
            {
                state.DisplayedItem = state.PendingItem;
                state.EquipLowering = false;
            }
        }
        else state.Equip = Math.Max(state.Equip - step, 0);
    }

    private void UpdateMovement(double delta)
    {
        bool grounded = ent.CollisionNormal.Z == 1 && !ent.IsFlying;
        double target = grounded ? Math.Clamp(ent.Velocity.Xy.Length / 0.1, 0, 1) : 0;
        state.BobStrength = Approach(state.BobStrength, target, delta, BobHalfLife);

        double stride = (ent.Position - ent.PrevPosition).Xy.Length;
        state.BobPhase += stride / tick.Interval * delta * StridePhase;
    }

    private PlayerViewModelPose ComputePose()
    {
        float equipAmount = Smooth((float)state.Equip);
        float crouchAmount = (float)state.Crouch;

        var offset = new Vec3(0, 0, MathF.Sin((float)state.Elapsed * 1.7f) * 0.006f);
        var rotation = new Vec3(0, MathF.Sin((float)state.Elapsed * 1.2f) * 0.008f, 0);

        offset.X -= state.Look.X * 0.06f;
        offset.Z += state.Look.Y * 0.05f;
        rotation.X -= state.Look.Y * 0.55f;
        rotation.Z -= state.Look.X * 0.85f;

        offset.Z -= equipAmount * EquipDropDistance;
        offset.Z -= crouchAmount * 0.025f;

        if (state.DisplayedItem != default)
        {
            ApplyBlockSwing(ref offset, ref rotation, state.PrimaryTime, PrimaryDuration);
            ApplyBlockSwing(ref offset, ref rotation, state.SecondaryTime, SecondaryDuration);
        }
        else
        {
            ApplyArmSwing(ref offset, ref rotation, state.PrimaryTime, PrimaryDuration);
            ApplyArmSwing(ref offset, ref rotation, state.SecondaryTime, SecondaryDuration);
        }

        return new(offset, rotation);
    }

    private void ApplyArmSwing(ref Vec3 offset, ref Vec3 rotation, double time, double duration)
    {
        if (time >= duration)
            return;

        float t = (float)(time / duration);
        float arc = MathF.Sin(MathF.Sqrt(t) * float.Pi);
        float lift = MathF.Sin(MathF.Sqrt(t) * float.Tau);
        float push = MathF.Sin(t * float.Pi);
        float twist = MathF.Sin(t * t * float.Pi);
        float yaw = arc * float.DegreesToRadians(70);

        offset.X -= arc * 0.3f;
        offset.Y -= push * 0.4f;
        offset.Z += lift * 0.4f;
        rotation.Y += twist * float.DegreesToRadians(20);
        rotation.Z -= yaw;

        float sinYaw = MathF.Sin(yaw);
        float versYaw = 1 - MathF.Cos(yaw);
        offset.X += SwingPivotDelta.X * versYaw - SwingPivotDelta.Y * sinYaw;
        offset.Y += SwingPivotDelta.Y * versYaw + SwingPivotDelta.X * sinYaw;
    }

    private void ApplyBlockSwing(ref Vec3 offset, ref Vec3 rotation, double time, double duration)
    {
        if (time >= duration)
            return;

        float t = (float)(time / duration);
        float arc = MathF.Sin(MathF.Sqrt(t) * float.Pi);
        float lift = MathF.Sin(MathF.Sqrt(t) * float.Tau);
        float push = MathF.Sin(t * float.Pi);
        float twist = MathF.Sin(t * t * float.Pi);

        offset.X -= arc * 0.4f;
        offset.Y -= push * 0.2f;
        offset.Z += lift * 0.2f;
        rotation.X += arc * float.DegreesToRadians(80);
        rotation.Y += arc * float.DegreesToRadians(20);
        rotation.Z += twist * float.DegreesToRadians(20);
    }

    private static double Approach(double value, double target, double delta, double halfLife) =>
        target + (value - target) * Math.Pow(0.5, delta / halfLife);

    private static float Smooth(float value) => value * value * (3 - 2 * value);

    private struct AnimState
    {
        public Ent DisplayedItem;
        public Ent PendingItem;
        public PlayerViewModelPose Pose;
        public double Elapsed;
        public double BobPhase;
        public double BobStrength;
        public double Equip;
        public double PrimaryTime;
        public double SecondaryTime;
        public double Crouch;
        public Vec2 Look;
        public bool Initialized;
        public bool EquipLowering;
    }
}
