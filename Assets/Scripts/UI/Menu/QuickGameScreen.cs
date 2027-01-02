using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

// The quick game: the players choose a rank and their items, the game invents a monster.
public sealed class QuickGameScreen : MenuScreen
{
    private const float SecondsPerFrame = 0.02f;
    private const string ChosenClass = "quick-rank--chosen";

    private readonly Func<SimulationCards> _getCards;
    private readonly Func<int> _getGroupRank;
    private readonly Func<string, BossData> _findStandardBoss;
    private readonly QuickItems _items;
    private readonly Action _onReady;
    private readonly VisualElement _ranks;
    private readonly Label _hint;
    private readonly VisualElement _itemTiles;
    private readonly VisualElement _last;
    private readonly VisualElement _lastMonster;
    private readonly Button _start;

    private int _rank;
    private BossInvention _invention;
    private IVisualElementScheduledItem _work;

    public QuickGameScreen(VisualElement root, Func<SimulationCards> getCards, Func<int> getGroupRank, Func<string, BossData> findStandardBoss, QuickItems items,
        Action onBack, Action onReady) : base(root, "quick-game-screen")
    {
        _getCards = getCards;
        _getGroupRank = getGroupRank;
        _findStandardBoss = findStandardBoss;
        _items = items;
        _onReady = onReady;
        _ranks = root.Q("quick-ranks");
        _hint = root.Q<Label>("quick-hint");
        _itemTiles = root.Q("quick-items");
        _last = root.Q("quick-last");
        _lastMonster = root.Q("quick-last-monster");
        _start = root.Q<Button>("quick-game-start-button");

        _ranks.Clear();
        for (int rank = 1; rank <= HeroGroup.MaxRank; rank++)
        {
            int choice = rank;
            var button = new Button(() => Choose(choice)) { name = $"quick-rank-{rank}" };
            button.AddToClassList("quick-rank");
            button.Add(new StarLabel(rank));
            _ranks.Add(button);
        }
        BindClick(root.Q<Button>("quick-game-back-button"), onBack);
        BindClick(_start, Invent);
        Bind(() => { }, Stop);
    }

    // Suggests a monster that fits the group, or the rank of the last one.
    public void Refresh()
    {
        Stop();
        BossData last = QuickMonster.Current?.Boss;
        SetVisible(_last, last != null);
        _lastMonster.Clear();
        if (last != null)
            _lastMonster.Add(new BannerCard(last.bossName, last.banner, _onReady) { name = "quick-last-card" }.WithStar(last.rank));
        ShowItems();
        Choose(last != null ? last.rank : Mathf.Clamp(_getGroupRank() + 1, 1, HeroGroup.MaxRank));
    }

    private void ShowItems()
    {
        _itemTiles.Clear();
        List<CardData> chosen = _items.GetChosen(_getGroupRank());
        foreach (CardData item in _items.GetAll())
        {
            CardView tile = null;
            tile = new CardView(item, () => tile.SetSelected(_items.Toggle(item, _getGroupRank()))) { name = "quick-item" };
            tile.SetSelected(chosen.Contains(item));
            _itemTiles.Add(tile);
        }
    }

    // Leaving the screen ends the search.
    public override void SetActive(bool isActive)
    {
        base.SetActive(isActive);
        if (!isActive)
            Stop();
    }

    private void Choose(int rank)
    {
        _rank = rank;
        for (int i = 0; i < _ranks.childCount; i++)
            _ranks[i].EnableInClassList(ChosenClass, i == rank - 1);
        _hint.text = Texts.Format($"Zwei Helden mit Rang {rank - 1} gewinnen etwa jeden zweiten Kampf.");
    }

    private void Invent()
    {
        SetBusy(true);
        _invention = new BossInvention(_getCards(), _rank);
        _work = _hint.schedule.Execute(Continue).Every(0);
    }

    // The trial fights take some seconds, during which the menu stays alive.
    private void Continue()
    {
        if (_invention == null)
            return;
        _invention.Run(SecondsPerFrame);
        _hint.text = Texts.Format($"{_invention.Boss.bossName} übt noch: {_invention.Progress * 100:F0} %");
        if (!_invention.IsComplete)
            return;
        BossInvention done = _invention;
        Stop();
        QuickMonster.Replace(done, _findStandardBoss);
        _onReady();
    }

    private void Stop()
    {
        _work?.Pause();
        _work = null;
        _invention = null;
        SetBusy(false);
    }

    private void SetBusy(bool isBusy)
    {
        _start.SetEnabled(!isBusy);
        _ranks.SetEnabled(!isBusy);
        _itemTiles.SetEnabled(!isBusy);
        _lastMonster.SetEnabled(!isBusy);
    }
}
