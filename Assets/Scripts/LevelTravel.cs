using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PinPop
{
    internal interface ILevelTravelSession : ISessionTransitionState
    {
        int Level { get; }
        int HighestLevel { get; }
        int Moves { get; }
        int Cleared { get; }
        bool InMenu { get; }
        bool Busy { get; }
        void SetTransitioning(bool transitioning);
        void SuspendForTravel();
        IEnumerator LoadLevelAsync(int level);
        void SetMenu(bool home);
        void AnimateEntrance();
        void PlayEntryChime();
    }

    internal interface ILevelTravelView
    {
        void Home(bool home);
        void Curtain(bool show, bool cartEntry = false);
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

        public IEnumerator Run(int level, Action showEntryHelp, Func<IEnumerator> playLessons, bool fromMap)
        {
            bool fromMenu = session.InMenu;
            bool firstPlay = fromMenu && level == 0 && session.HighestLevel == 0 && !tutorialSeen();
            bool reuseBoard = fromMenu && session.Level == level && !session.Finished && !session.Busy
                && session.Cleared == 0 && session.Moves == PinPopEconomy.MoveBudget(level);
            bool cartEntry = fromMenu || fromMap || level != session.Level;
            float hold = cartEntry ? FestivalCartTransition.Duration : BowlingTransition.Duration;
            session.SuspendForTravel();
            session.SetTransitioning(true);
            bool completed = false;
            try
            {
                view.Curtain(true, cartEntry);
                // Keep the old screen visible until the cover has fully drawn.
                yield return new WaitForEndOfFrame();
                float presentedAt = Time.realtimeSinceStartup;
                yield return new WaitForSecondsRealtime(BowlingTransition.CoverDuration);
                yield return new WaitForEndOfFrame();
                if (!reuseBoard) yield return session.LoadLevelAsync(level);
                session.SetMenu(false);
                view.Home(false);
                if (!cartEntry) session.AnimateEntrance();
                while (Time.realtimeSinceStartup-presentedAt < hold) yield return null;
                yield return new WaitForEndOfFrame();
                yield return view.FinishCurtain();
                yield return playLessons();
                if (firstPlay) yield return new WaitForSecondsRealtime(.25f);
                completed = true;
            }
            finally
            {
                session.SetTransitioning(false);
                if (!completed) view.Curtain(false);
            }

            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            session.PlayEntryChime();
            view.Refresh();
            showEntryHelp();
        }
    }
}
