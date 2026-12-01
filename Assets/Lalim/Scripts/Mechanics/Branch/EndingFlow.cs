using Lalim.Core;
using UnityEngine;

namespace Lalim.Mechanics.Branch
{
    /// <summary>
    /// Plays the ending: resolves it from the three branch choices, stores it in the save and loads the
    /// ending scene; while that scene isn't built, the end credits (or the main menu if they aren't in the
    /// build either). Called in Maguayan's temple once the third <i>mutya</i> is offered.
    /// </summary>
    public static class EndingFlow
    {
        public static void Play(string resumeScene)
        {
            SaveData save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            Ending ending = EndingResolver.Resolve(save);
            string next = Application.CanStreamedLevelBeLoaded(GameConstants.Scenes.ENDING) ? GameConstants.Scenes.ENDING
                : Application.CanStreamedLevelBeLoaded(GameConstants.Scenes.CREDITS) ? GameConstants.Scenes.CREDITS
                : GameConstants.Scenes.MAIN_MENU;
            if (next != GameConstants.Scenes.ENDING)
                Debug.LogWarning($"[Ending] {ending}: the '{GameConstants.Scenes.ENDING}' scene isn't built yet, going to {next}.");
            if (save != null)
            {
                save.endingId = (int)ending;
                save.lastSceneName = next == GameConstants.Scenes.ENDING ? next : resumeScene;   // Continue never reopens the credits
                save.lastCheckpointId = null;
            }
            SaveManager.Instance?.AutoSave();
            SceneLoader.Ensure().LoadScene(next, true, true);
        }
    }
}
