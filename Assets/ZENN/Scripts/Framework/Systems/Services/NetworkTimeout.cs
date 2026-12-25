using System.Threading.Tasks;

/*
    NetworkTimeout: lets the game stop waiting for a network call that takes too long.
    Without it, a phone with a bad connection would sit on the loading screen until the request gave up by itself.

    Terms
    - Timeout: the longest we are willing to wait. When it runs out we carry on with what we have (the local save,
      the asset values). The request itself is not cancelled; the caller simply ignores its late answer.
*/
namespace ZENN.Systems
{
    public static class NetworkTimeout
    {
        //=============================================================================================
        // Custom Methods
        //=============================================================================================

        //---------------------------Waiting-------------------------------
        // True if the task finished in time, false if the time ran out first
        public static async Task<bool> FinishesInTimeAsync(Task task, int seconds)
        {
            Task winner = await Task.WhenAny(task, Task.Delay(seconds * 1000));
            return winner == task;
        }
    }
}
