using DevoidEngine.Core;
using DevoidEngine.InputSystem;
using DevoidEngine.Rendering;

namespace DevoidEngine.Nodes
{
    public class Node
    {
        public Guid Id { get; set; }
        public int Handle = -1;
        public string Name = string.Empty;
        public virtual NodeTickMode TickMode { get; set; } = NodeTickMode.Play;

        public bool IsInitialized = false;
        public bool Active = true;
        public ulong CreationTick = 0;

        public bool IsInsideTree { get; private set; }




        public Scene Scene
        {
            get => scene;
            set
            {
                scene = value;
                SetSceneInChildren(scene);
            }
        }

        public Node? Parent;
        public List<Node> Children;

        private Scene scene = null!;

        public override string ToString() => $"Node {Name}";

        public Node()
        {
            Children = [];
        }
        public void TreeEntered()
        {
            if (IsInsideTree)
                return;

            IsInsideTree = true;
            OnTreeEntered();

            for (int i = 0; i < Children.Count; i++)
                Children[i].TreeEntered();
        }

        public void TreeExited()
        {
            if (!IsInsideTree)
                return;

            for (int i = 0; i < Children.Count; i++)
                Children[i].TreeExited();

            OnTreeExited();
            IsInsideTree = false;
        }

        public bool IsInSceneTree() => Scene?.IsInTree ?? false;
        public Viewport GetViewport()
        {
            return GetAncestor<Viewport>() ?? (IsInSceneTree() ? Engine.Instance.SceneTree.RootViewport : throw new Exception($"'{this.GetType().Name}' Node not in scene tree"));
        }
        internal void PropagateInput(ref InputEvent e)
        {
            if (!Active || !IsInsideTree)
                return;

            OnInput(ref e);

            foreach (Node child in Children)
            {
                if (e.Consumed)
                    return;

                child.PropagateInput(ref e);
            }
        }

        internal void PropagateUnhandledInput(ref InputEvent e)
        {
            if (!Active || !IsInsideTree || e.Consumed)
                return;

            OnUnhandledInput(ref e);

            foreach (Node child in Children)
            {
                if (e.Consumed)
                    return;

                child.PropagateUnhandledInput(ref e);
            }
        }
        public void Destroy()
        {
            DetachFromParent();

            OnDestroy();

            IsInitialized = false;
            Children.Clear();
        }
        public void Start()
        {
            if (IsInitialized)
                return;
            IsInitialized = true;
            OnStart();

            for (int i = 0; i < Children.Count; i++)
                Children[i].Start();
        }
        public void Tick(float dt)
        {
            OnTick(dt);

            for (int i = 0; i < Children.Count; i++)
                Children[i].Tick(dt);
        }
        public void TickFixed(float dt)
        {
            OnTickFixed(dt);

            for (int i = 0; i < Children.Count; i++)
                Children[i].TickFixed(dt);
        }
        public void Render()
        {
            OnRender();

            for (int i = 0; i < Children.Count; i++)
                Children[i].Render();
        }

        protected virtual void OnTreeEntered() { }
        protected virtual void OnTreeExited() { }
        protected virtual void OnStart() { }
        protected virtual void OnTick(float dt) { }
        protected virtual void OnTickFixed(float dt) { }
        protected virtual void OnRender() { }
        protected virtual void OnInput(ref InputEvent e) { }
        protected virtual void OnUnhandledInput(ref InputEvent e) { }

        public virtual void SetParent(Node? node, bool keepWorldTransform = false)
        {
            node ??= scene?.Root;

            if (Parent == node)
                return;

            for (Node? current = node; current != null; current = current.Parent)
            {
                if (current == this)
                    throw new InvalidOperationException("Cannot create a hierarchy cycle.");
            }

            if (IsInsideTree)
                TreeExited();

            Parent?.Children.Remove(this);
            Parent = node;

            if (node != null)
            {
                node.Children.Add(this);
                Scene = node.Scene;
            }
            else
            {
                Scene = null!;
            }

            if (node?.IsInsideTree == true)
                TreeEntered();
        }
        internal void DetachFromParent()
        {
            if (IsInsideTree)
                TreeExited();

            Parent?.Children.Remove(this);
            Parent = null;
            Scene = null!;
        }
        public void RemoveFromParent()
        {
            SetParent(null);
        }

        public void RemoveChild(Node child)
        {
            if (child.Parent != this)
                return;

            child.SetParent(null);
        }

        public void ClearChildren()
        {
            for (int i = Children.Count - 1; i >= 0; i--)
            {
                Node child = Children[i];
                scene?.RemoveNode(child);
            }
        }
        public T? GetAncestor<T>() where T : Node
        {
            Node? current = Parent;

            while (current != null)
            {
                if (current is T result)
                    return result;

                current = current.Parent;
            }

            return null;
        }
        protected virtual void OnDestroy()
        {
        }

        //[MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void SetSceneInChildren(Scene scene)
        {
            // Now, this could be a part of the property setter itself, but 
            // according to a certain someone, its better discipline to keep setters that modify class
            // values.
            // i do wonder the miniscule performance benefit of inlining this.
            // while a gross oversimplification of how the CPU executes machine code,
            // by inlining this method, we can avoid another jump function
            // im sure the compiler probably inlines this anyway without manual intervention.
            // holy overthinking
            for (int i = 0; i < Children.Count; i++)
                Children[i].Scene = scene;
        }

        public virtual void InitializeTransforms() { }
        public virtual void CapturePreviousTransform() { }
        public virtual void ClearTransform() { }
    }
}