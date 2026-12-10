namespace Craftdig;

/// <summary>Synchronizes interpolation poses, camera look vector, and player flags after live AlvorBridge edits.</summary>
public class CraftdigBridgeMutationHook(CraftdigBridgeLookup lookup) : IBridgeEntMutationHook
{
    public void OnEntMutated(InjectorScope scope, Ent ent, string componentName)
    {
        if (scope is not DimensionScope dimension || !ent.IsAlive)
            return;

        var localPlayer = lookup.FindLocalPlayer(dimension);

        if (localPlayer != null && localPlayer.IsAlive && ent.Equals((Ent)localPlayer))
        {
            ApplyPlayerMutation(dimension, localPlayer, componentName);
            return;
        }

        if (!EndsWithToken(componentName, "Position"))
            return;

        if (ent.HasId && lookup.FindService<DimensionEntIndex>(dimension) is { } index
            && index.TryGet(ent.Id, out var target) && target.HasPosition)
        {
            target.PrevPosition = target.Position;
        }
    }

    private void ApplyPlayerMutation(DimensionScope dimension, PlayerEnt player, string componentName)
    {
        if (EndsWithToken(componentName, "Position") && player.HasPosition)
        {
            player.PrevPosition = player.Position;
            player.BlockSelectionLastComputed = 0;
            return;
        }

        if (EndsWithToken(componentName, "LookAt") && player.HasLookAt)
        {
            var playerScope = lookup.FindChildScope<PlayerScope>(dimension);
            var camera = playerScope != null ? lookup.FindService<PlayerCamera>(playerScope) : null;
            camera?.SetLookAt(player.LookAt.Swizzle());
            player.BlockSelectionLastComputed = 0;
            return;
        }

        if (EndsWithToken(componentName, "IsCreativePlayer"))
        {
            if (player.HasIsCreativePlayer && !player.IsCreativePlayer && player.HasIsFlying && player.IsFlying)
                player.IsFlying = false;

            player.InventoryRevision++;
            return;
        }

        if (EndsWithToken(componentName, "HotBarIndex"))
            player.InventoryRevision++;
    }

    private bool EndsWithToken(string name, string token) =>
        name.Equals(token, StringComparison.OrdinalIgnoreCase)
        || (name.Length > token.Length && name[^(token.Length + 1)] == '.'
            && name.AsSpan(name.Length - token.Length).Equals(token, StringComparison.OrdinalIgnoreCase));
}
