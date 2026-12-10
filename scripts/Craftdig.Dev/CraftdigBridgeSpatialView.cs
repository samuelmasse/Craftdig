namespace Craftdig;

/// <summary>Exposes Craftdig's live swizzled render-space camera pose and Dimension Ent bounds to AlvorBridge.</summary>
public class CraftdigBridgeSpatialView(CraftdigBridgeLookup lookup, RootCanvas canvas) : IBridgeSpatialView
{
    public bool TryCaptureCamera(InjectorScope scope, out BridgeCameraSnapshot camera)
    {
        if (scope is not DimensionScope dimension)
        {
            camera = default;
            return false;
        }

        var playerScope = lookup.FindChildScope<PlayerScope>(dimension);

        if (playerScope == null)
        {
            camera = default;
            return false;
        }

        var playerInstances = playerScope.SnapshotInstances();
        var playerEnt = lookup.FindService<PlayerEnt>(playerInstances);
        var playerCamera = lookup.FindService<PlayerCamera>(playerInstances);
        var perspective = lookup.FindService<PlayerPerspective>(playerInstances);

        if (playerEnt == null || !playerEnt.IsAlive || !playerEnt.HasPosition || playerCamera == null || perspective == null)
        {
            camera = default;
            return false;
        }

        var crouch = lookup.FindService<PlayerCrouch>(playerInstances);
        var worldScope = lookup.FindAncestorScope<WorldScope>(dimension);
        var tick = worldScope != null ? lookup.FindService<WorldTick>(worldScope) : null;
        var alpha = tick != null ? (float)Math.Clamp(tick.Alpha, 0, 1) : 1f;
        var eyeWorld = playerEnt.HasPrevPosition
            ? Vec3d.Lerp(playerEnt.PrevPosition, playerEnt.Position, alpha)
            : playerEnt.Position;

        if (crouch != null)
            eyeWorld.Z += crouch.CameraOffset;

        playerCamera.ComputeVectors();
        var size = canvas.Size;
        var width = (int)Math.Max(1u, size.X);
        var height = (int)Math.Max(1u, size.Y);
        var fovY = Math.Clamp(perspective.Fov, 10f, 170f) * MathF.PI / 180f;

        camera = new(
            (Vec3)eyeWorld.Swizzle(),
            playerCamera.LookAt,
            playerCamera.Up,
            Vec3.UnitY,
            fovY,
            width,
            height,
            (Ent)playerEnt);
        return true;
    }

    public bool TryGetTransform(InjectorScope scope, Ent ent, out BridgeEntTransform transform)
    {
        if (scope is not DimensionScope)
        {
            transform = default;
            return false;
        }

        if (ent.IsSection || ent.IsChunk)
        {
            transform = default;
            return false;
        }

        if (ent.IsBlockParticle && ent.HasBlockParticlePosition)
        {
            var radius = ent.HasBlockParticleSize ? Math.Max(0.08f, ent.BlockParticleSize * 0.5f) : 0.1f;
            transform = new((Vec3)ent.BlockParticlePosition.Swizzle(), null, radius, null);
            return true;
        }

        if (!ent.HasPosition)
        {
            transform = default;
            return false;
        }

        if (ent.HasStoredStation && ent.StoredStation != StationKind.None)
        {
            var loc = ent.Position.ToLoc();
            var center = (Vec3)((Vec3d)loc + new Vec3d(0.5)).Swizzle();
            var box = SwizzleBox(new Box3d(loc, loc + Vec3i.One));
            transform = new(center, null, 0.55f, box);
            return true;
        }

        var worldPos = ent.Position;

        if (ent.HasDroppedItem && ent.DroppedItem != default)
            worldPos.Z += 0.14;

        Box3? worldBox = null;
        var centerWorld = worldPos;
        var entRadius = 0.35f;

        if (ent.HasHitBox)
        {
            var translated = ent.HitBox.Translated(worldPos);
            worldBox = SwizzleBox(translated);
            centerWorld = translated.Center;
            entRadius = Math.Max(0.2f, (float)(translated.HalfSize.Length * 0.75));
        }

        Vec3? forward = ent.HasLookAt && ent.LookAt != default
            ? ent.LookAt.Swizzle().NormalizedOrZero
            : null;
        transform = new((Vec3)centerWorld.Swizzle(), forward, entRadius, worldBox);
        return true;
    }

    private Box3 SwizzleBox(Box3d box)
    {
        var min = (Vec3)box.Min.Swizzle();
        var max = (Vec3)box.Max.Swizzle();
        return new(Vec3.Min(min, max), Vec3.Max(min, max));
    }
}
