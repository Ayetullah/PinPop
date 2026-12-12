using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PinPop
{
    internal interface ILevelTravelSession
    {
        int Level { get; }
        int HighestLevel { get; }
        int Moves { get; }
        int Cleared { get; }
        bool InMenu { get; }
        bool Finished { get; }
        bool Busy { get; }
        bool Transitioning { get; set; }
        void SuspendForTravel();
        IEnumerator LoadLevelAsync(int level);
        void SetMenu(bool home);
        void AnimateEntrance();
        void PlayEntryChime();
    }

    internal interface ILevelTravelView
    {
        void Home(bool home);
        void Curtain(bool show, int level = -1, bool quietEntry = false);
        IEnumerator FinishCurtain();
        void Refresh();
    }

    internal sealed class LevelTravel
    {
        readonly ILevelTravelSession session;
        readonly ILevelTravelView view;
        readonly Func<bool> tutorialSeen;

        public LevelTravel(ILevelTravelSession session, ILevelTravelView view, Func<bool> tutorialSeen)
        {
            this.session = session;
            this.view = view;
            this.tutorialSeen = tutorialSeen;
        }

        public IEnumerator Run(int level, Action showEntryHelp)
        {
            bool fromMenu = session.InMenu;
            bool firstPlay = fromMenu && level == 0 && session.HighestLevel == 0 && !tutorialSeen();
            bool reuseBoard = fromMenu && session.Level == level && !session.Finished && !session.Busy
                && session.Cleared == 0 && session.Moves == PinPopEconomy.MoveBudget(level);
            float hold = firstPlay ? BowlingTransition.CoverDuration : BowlingTransition.Duration;
            session.SuspendForTravel();
            session.Transitioning = true;
            bool completed = false;
            try
            {
                view.Curtain(true, level, firstPlay);
                // Keep the old screen visible until the cover has fully drawn.
                yield return new WaitForEndOfFrame();
                float presentedAt = Time.realtimeSinceStartup;
                yield return new WaitForSecondsRealtime(BowlingTransition.CoverDuration);
                yield return new WaitForEndOfFrame();
                if (!reuseBoard) yield return session.LoadLevelAsync(level);
                session.SetMenu(false);
                view.Home(false);
                if (!fromMenu) session.AnimateEntrance();
                while (Time.realtimeSinceStartup-presentedAt < hold) yield return null;
                yield return new WaitForEndOfFrame();
                yield return view.FinishCurtain();
                if (firstPlay) yield return new WaitForSecondsRealtime(.25f);
                completed = true;
            }
            finally
            {
                session.Transitioning = false;
                if (!completed) view.Curtain(false);
            }

            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            session.PlayEntryChime();
            view.Refresh();
            showEntryHelp();
        }
    }
}
