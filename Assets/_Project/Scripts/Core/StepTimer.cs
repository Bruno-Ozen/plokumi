using System;

namespace Plokumi.Core
{
    public class StepTimer
    {
        float interval;
        float time;
        bool startFlag;

        public StepTimer(float interval)
        {
            this.interval = interval;
            startFlag = false;
        }

        public void CountTime(float deltaTime)
        {
            if (startFlag)
            {
                time += deltaTime;

                if (time > interval)
                {
                    // Notify subscribers?
                }
            }
        }

        public void StartTimer(){

        }

        void Reset()
        {
            time = 0;
        }

    }
}
