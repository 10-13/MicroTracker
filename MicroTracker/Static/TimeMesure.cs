namespace MicroTracker.Static
{
    public class TimeMesure
    {
        private DateTime _start;
        public TimeMesure()
        {
            _start = DateTime.Now;
        }

        public void End()
        {
            var end = DateTime.Now;
            var elapsed = end - _start;
            System.Diagnostics.Debug.WriteLine($"Elapsed:{elapsed}");
        }

        public static void Mesure(string text, Action action)
        {
            var start = DateTime.Now;
            action();
            var end = DateTime.Now;
            var elapsed = end - start;
            System.Diagnostics.Debug.WriteLine($"Elapsed:{elapsed}");
        }

        public static async void MesureTask(string text, Task action)
        {
            var start = DateTime.Now;
            await action.WaitAsync(new CancellationToken());
            var end = DateTime.Now;
            var elapsed = end - start;
            System.Diagnostics.Debug.WriteLine($"Elapsed:{elapsed}");
        }
    }
}
