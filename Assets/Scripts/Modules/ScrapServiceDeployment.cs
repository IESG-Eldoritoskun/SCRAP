using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

internal static class ScrapServiceDeployment
{
    private static readonly Vector3 Workshop = new(31, 0, -7);
    private static readonly Vector3[] Destinations =
    {
        new(-152, 0, 69), new(113, 0, -379), new(301, 0, 221)
    };

    internal static int SpreadWorkshopFleet(ScrapHybridWorld world)
    {
        var robots = new List<ScrapServiceRobot>();
        foreach (var root in world.gameObject.scene.GetRootGameObjects())
            foreach (var robot in root.GetComponentsInChildren<ScrapServiceRobot>(true))
            {
                // Keep the technician and charger near the workshop.
                if ((robot.transform.position - Workshop).sqrMagnitude > 65f * 65f) continue;
                if (robot.name.Contains("escolta", StringComparison.OrdinalIgnoreCase) ||
                    robot.name.Contains("Asistente explorador - 01", StringComparison.Ordinal))
                    robots.Add(robot);
            }

        robots.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        int deployed = 0;
        foreach (var robot in robots)
        {
            if (deployed == Destinations.Length) break;
            if (TryMove(robot, world.transform, Destinations[deployed])) deployed++;
        }
        return deployed;
    }

    private static bool TryMove(ScrapServiceRobot robot, Transform exterior, Vector3 destination)
    {
        if (!robot.TryGetComponent<NavMeshAgent>(out var agent) || !agent.enabled) return false;
        var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
        if (!NavMesh.SamplePosition(destination, out var home, 9f, filter)) return false;

        var path = new NavMeshPath();
        Vector3[] offsets = { Vector3.forward * 13f, Vector3.back * 12f, Vector3.left * 12f, Vector3.right * 12f };
        foreach (var offset in offsets)
        {
            if (!NavMesh.SamplePosition(home.position + offset, out var turn, 7f, filter) ||
                (home.position - turn.position).sqrMagnitude < 36f ||
                !NavMesh.CalculatePath(home.position, turn.position, filter, path) ||
                path.status != NavMeshPathStatus.PathComplete) continue;

            if (!agent.Warp(home.position)) return false;
            if (robot.group) robot.group.members = Array.FindAll(robot.group.members, member => member != agent);
            robot.transform.SetParent(exterior, true);
            robot.group = null;
            robot.patrol = true;
            robot.patrolPoints = new[] { home.position, turn.position };
            return true;
        }
        return false;
    }
}
