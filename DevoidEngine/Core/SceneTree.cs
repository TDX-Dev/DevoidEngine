using DevoidEngine.InputSystem;
using DevoidEngine.Rendering;

namespace DevoidEngine.Core
{
    public class SceneTree
    {
        public Viewport RootViewport { get; private set; } = null!;
        public Scene? CurrentScene { get; private set; }

        public ulong TickCount = 0;
        public ulong TickPhysicsCount = 0;

        public void Initialize()
        {
            RootViewport = new Viewport();
        }

        public void Input(ref InputEvent e)
        {
            if (CurrentScene == null)
                return;

            //Console.WriteLine($"Input: {e.Value}");

            CurrentScene.Root.PropagateInput(ref e);
        }

        public void UnhandledInput(InputEvent e)
        {
            if (CurrentScene == null)
                return;

            CurrentScene.Root.PropagateUnhandledInput(ref e);
        }

        public Scene LoadScene(Scene scene)
        {
            if (CurrentScene != null)
            {
                CurrentScene.OnTreeExited();
                CurrentScene.Root.SetParent(null, true);
            }

            CurrentScene = scene;

            CurrentScene.Root.SetParent(RootViewport, true);
            RootViewport.TargetScene = CurrentScene;
            scene.OnTreeEntered();
            return scene;
        }

        public void Tick(float dt)
        {
            Console.WriteLine("Mouse scroll value: " + Engine.InputSystem.MouseScroll);


            RootViewport.Tick(dt);
            TickCount++;
        }

        public void TickFixed(float dt)
        {
            RootViewport.TickFixed(dt);
            TickPhysicsCount++;
        }
    }
}
