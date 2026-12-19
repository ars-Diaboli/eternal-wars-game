using Godot;

namespace EternalWars.Godot.Shared;

/// <summary>
/// What an app does last, when its root leaves the tree at quit. A C# wrapper of a reference-counted engine object (a style box, a
/// material, a mesh) holds the object until .NET finalizes the wrapper, on .NET's own thread. An app that quits with such wrappers
/// collected and not yet finalized lets that thread release them while the engine is being taken down, which the engine answers with
/// "Leaked unsafe reference" errors and, now and then, a crash at exit. So the garbage is finalized here, while the engine is whole,
/// what the finalizers left waiting in the physics servers is run, and no collection is started in the little that is left to run.
/// </summary>
public static class EngineExit
{
    /// <summary>The memory the rest of the quit may take before .NET collects again.</summary>
    private const long QuitAllowance = 32L * 1024 * 1024;

    /// <summary>Finalize unreachable managed wrappers while the engine is still running.</summary>
    public static void CollectResources()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
    }

    /// <summary>Finalizes what is garbage now and holds the collector back for the rest of the quit. Call it at the end of the root's <c>_ExitTree</c>.</summary>
    public static void FinalizeGarbage()
    {
        CollectResources();
        CollectResources(); // what the finalizers let go of
        try
        {
            GC.TryStartNoGCRegion(QuitAllowance); // collects once more to make the room
        }
        catch (InvalidOperationException)
        {
            // already held back
        }
        catch (ArgumentOutOfRangeException)
        {
            // this runtime allows less; the quit goes on with the garbage already finalized
        }

        GC.WaitForPendingFinalizers();

        // A finalizer frees its object on .NET's thread, and a physics server queues what another thread asks of it until the main thread
        // next gives it something to do. No frame follows a quit, so the queued frees would be reported as leaked shapes (12 of them in the
        // smoke scenario game-hero-armies): making and freeing a shape here runs them. Reading a value from the server does not.
        PhysicsServer3D.FreeRid(PhysicsServer3D.SphereShapeCreate());
        PhysicsServer2D.FreeRid(PhysicsServer2D.CircleShapeCreate());
    }
}
