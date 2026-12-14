namespace Tactics
{
    public readonly struct Move
    {
        public int From { get; }
        public int To { get; }
        public int Captured { get; }
        public bool IsCapture => Captured >= 0;

        public Move(int from, int to, int captured = -1)
        {
            From = from;
            To = to;
            Captured = captured;
        }
    }
}
