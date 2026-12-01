using System;

namespace ToTheStars.Runtime.Config
{
    /// <summary>
    /// Wspólna logika komponentów korzystających ze strojenia: znajduje aktywny <see cref="GameTuning"/>,
    /// nasłuchuje zmian wartości i przełączenia presetu, woła <c>onChanged</c>. Pamiętaj o <see cref="Dispose"/>.
    /// </summary>
    public sealed class TuningBinding : IDisposable
    {
        readonly Action onChanged;

        public GameTuning Current { get; private set; }

        public TuningBinding(Action onChanged)
        {
            this.onChanged = onChanged ?? throw new ArgumentNullException(nameof(onChanged));
            GameConfig.ActiveTuningChanged += OnActiveTuningChanged;
            Attach(GameConfig.FindActiveTuning());
        }

        public void Dispose()
        {
            GameConfig.ActiveTuningChanged -= OnActiveTuningChanged;
            Attach(null);
        }

        void Attach(GameTuning tuning)
        {
            if (Current != null) Current.Changed -= OnTuningChanged;
            Current = tuning;
            if (Current != null) Current.Changed += OnTuningChanged;
        }

        void OnActiveTuningChanged(GameTuning tuning)
        {
            Attach(tuning);
            onChanged();
        }

        void OnTuningChanged(GameTuning _) => onChanged();
    }
}
