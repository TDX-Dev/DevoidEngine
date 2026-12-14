namespace DevoidEngine.InputSystem
{
    public class InputRouter
    {
        private readonly Stack<IInputLayer> _layers;

        public InputRouter()
        {
            _layers = [];
        }

        public void Push(IInputLayer layer) => _layers.Push(layer);

        public bool Route(ref InputEvent e)
        {
            foreach (var layer in _layers)
            {
                if (layer.Handle(ref e))
                {
                    e.Consumed = true;
                    return true;
                }
            }

            return false;
        }
    }
}
