# Scene Switching
A core pain point that I noticed was that switching between scenes took around 100 ms an average in CPU time in addition to periodic GPU time around that same ballpark if not more as seen in the "Performance/SceneSwitching/Before.png".
This was rectified in two passes, one was a complete shift of the scene switcher manager script to a service that runs and survives switching scenes from the start, this allow for far easer integration of what truly made a difference which was the AsyncOperation method, in short, instead of an instance switch that forced the main thread to stop and wait for the render thread to complete it's work, there is now a gradual switch, waiting from one scene to be dealt with before loading the next one. A dedicated transition period if you will... (In addition to some cleanup and standardizations made to the bootstrap "ILoadable").
The next pass was going over the TMP elements as they show to be the remaining pain point when switching from scene to scene. Unchecking recast target for cosmetic elements and automatic systems that has no use it being on...

Pass one can be seen in "Performance/SceneSwitching/After.png" 

Pass two can be seen in "Performance/SceneSwitching/AfterAdditional.png"