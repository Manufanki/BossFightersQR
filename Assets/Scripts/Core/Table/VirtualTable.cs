using System;
using System.Collections.Generic;
using System.Linq;

// The cards of all heroes who play with virtual cards: decks, hands, piles and items. Moves the
// cards wherever the rules or an effect say so and asks the heroes when they have a choice. Heroes
// with printed cards may sit at the same table; they are told what to do with their cards.
public sealed class VirtualTable : ICardTable
{
    public const int SlimeCards = 20;

    // Only for heroes whose cards are not known.
    private const int DefaultHandLimit = 6;

    private readonly Dictionary<Player, CardPiles> _byPlayer;
    private readonly IRandom _random;
    private readonly CardData _slime;
    private readonly Dictionary<CardData, int> _usesLeft;
    private GameSession _session;
    private SpecialRule _nextPile;

    // Only the heroes with virtual cards.
    public IReadOnlyList<CardPiles> Seats { get; }
    public IReadOnlyList<CardData> Items { get; }
    public int SlimePile { get; private set; } = SlimeCards;
    public CardPiles this[Player player] => _byPlayer[player];

    // Raised whenever a card has moved.
    public event Action OnChanged;

    public bool LetsPlayersChoose => true;
    public bool MovesCardsOf(Player player) => player != null && _byPlayer.ContainsKey(player);

    // One deck per player, null for a hero with printed cards. Without a choice of items the group owns
    // those of its rank.
    public VirtualTable(IReadOnlyList<Player> players, IReadOnlyList<IReadOnlyList<CardData>> decks, IReadOnlyCollection<CardData> cards, int rank, IRandom random,
        IEnumerable<CardData> items = null)
    {
        _random = random;
        Seats = players.Zip(decks, (player, deck) => (player, deck)).Where(seat => seat.deck != null).Select(seat =>
        {
            var piles = new CardPiles { Player = seat.player };
            piles.DrawPile.AddRange(seat.deck);
            CardPiles.Shuffle(piles.DrawPile, random);
            return piles;
        }).ToList();
        _byPlayer = Seats.ToDictionary(piles => piles.Player);
        Items = Sort(items ?? GetItemsOfRank(cards, rank));
        _usesLeft = Items.Where(item => item.usesPerHero > 0).ToDictionary(item => item, item => item.usesPerHero * Seats.Count);
        _slime = cards.FirstOrDefault(card => card != null && HasRule(card, SpecialRule.RecoverLostCards));
    }

    public static IEnumerable<CardData> GetItemsOfRank(IEnumerable<CardData> cards, int rank) => cards.Where(card => card != null && card.isItem && card.fromRank <= rank);

    public static List<CardData> Sort(IEnumerable<CardData> items) => items.OrderBy(card => card.fromRank).ThenBy(card => card.cardName, StringComparer.Ordinal).ToList();

    // The hand limit depends on tokens, so the first cards are drawn when the fight starts.
    internal void Begin(GameSession session)
    {
        _session = session;
        DrawUp();
    }

    // Before the fight: the hero starts with this card. It counts for the hand limit.
    public void PutInHand(Player player, CardData card) => this[player].Hand.Add(card);

    public static int GetHandLimit(Player player) =>
        player.HasKnownCards ? player.HandLimit : Math.Max(0, DefaultHandLimit - player.HandLimitReduction);

    public IEnumerable<CardData> GetItems(Player player) =>
        Items.Where(item => item.heroType == HeroType.All || item.heroType == player.HeroType);

    // Null if the item can be used as often as the heroes like.
    public int? GetUsesLeft(CardData item) => _usesLeft.TryGetValue(item, out int uses) ? uses : (int?)null;

    // What the current player has to do before anything else, or None.
    public bool MustPlayFromPile => _session.CanScanCard && _session.IsNextCardFromPile && MovesCardsOf(_session.CurrentPlayer);
    public bool MustPlayRandomCard(Player player) =>
        player.GetTokens(StatusEffectType.Panic) > 0 || player.Curses.Any(curse => curse.ForcesRandomCard);

    private static bool MustDiscardFirst(Player player) => player.Curses.Any(curse => curse.ForcesDiscard);

    // Why the current player may not play this card from their hand now, or null.
    public string FindObstacle(CardData card)
    {
        Player player = _session.CurrentPlayer;
        if (!_session.CanScanCard && !_session.IsWaitingForCard)
            return Texts.Get("Gerade ist keine Aktion möglich.");
        if (_session.IsNextCardFromPile)
            return Texts.Get("Jetzt wird die oberste Karte des Nachziehstapels gespielt.");
        if (MustPlayRandomCard(player))
            return Texts.Get("Du musst eine zufällige Handkarte spielen.");
        return FindCardObstacle(player, card);
    }

    private string FindCardObstacle(Player player, CardData card)
    {
        if (_session.NextPlay.MustAttack && !card.Contains(CardKind.Attack))
            return Texts.Get("Diese Aktion erlaubt nur eine Handkarte mit einem Angriff oder den Trinkschlauch.");

        int others = this[player].Hand.Count - 1;
        if (MustDiscardFirst(player) && others < 1)
            return Texts.Get("Dein Fluch verlangt, dass du zuvor eine andere Handkarte abwirfst.");
        if (PutsHandCardBack(card) && others < (MustDiscardFirst(player) ? 2 : 1))
            return Texts.Get("Du brauchst eine weitere Handkarte, die du auf den Nachziehstapel legst.");
        return null;
    }

    public string FindItemObstacle(CardData item)
    {
        if (!_session.CanScanCard && !_session.IsWaitingForCard)
            return Texts.Get("Gerade ist keine Aktion möglich.");
        if (GetUsesLeft(item) == 0)
            return Texts.Get("Davon ist nichts mehr übrig.");
        if (_session.IsNextCardFromPile && !(_session.NextPlay.CanSortPile && HasRule(item, SpecialRule.SortTopThree)))
            return Texts.Get("Jetzt wird die oberste Karte des Nachziehstapels gespielt.");
        if (_session.NextPlay.MustAttack && !IsWaterskin(item))
            return Texts.Get("Diese Aktion erlaubt nur eine Handkarte mit einem Angriff oder den Trinkschlauch.");
        return null;
    }

    private static bool IsWaterskin(CardData item) =>
        item.effects.Exists(effect => effect is HealCardEffect { targetMode: TargetMode.ActivePlayer });

    private static bool PutsHandCardBack(CardData card) =>
        card.effects.Exists(effect => effect is DrawCardEffect { targetMode: TargetMode.ActivePlayer } draw && draw.cardsToDraw.IsNegative);

    public static bool HasRule(CardData card, SpecialRule rule) =>
        card.effects.Exists(effect => effect is SpecialCardEffect special && special.rule == rule);

    // Somebody with printed cards shows them to the camera instead.
    private bool ContinueToNextCard() => MovesCardsOf(_session.CurrentPlayer) && _session.ContinueToNextCard();

    // Taps of the current player. A message that only informs is confirmed by the next card.
    public bool PlayFromHand(CardData card)
    {
        if (!ContinueToNextCard())
            return false;

        CardPiles piles = this[_session.CurrentPlayer];
        if (!piles.Hand.Contains(card) || FindObstacle(card) != null)
            return false;

        PlayHandCard(piles, card);
        return true;
    }

    // Panic and one of the curses leave the choice to chance.
    public bool PlayRandomCard()
    {
        if (!ContinueToNextCard() || _session.IsNextCardFromPile)
            return false;

        Player player = _session.CurrentPlayer;
        List<CardData> playable = this[player].Hand.Where(card => FindCardObstacle(player, card) == null).ToList();
        if (playable.Count == 0)
            return false;

        PlayHandCard(this[player], playable[_random.Range(0, playable.Count)]);
        return true;
    }

    private void PlayHandCard(CardPiles piles, CardData card)
    {
        piles.Hand.Remove(card);
        if (MustDiscardFirst(piles.Player))
        {
            Ask(piles, Texts.Get("Fluch"), Texts.Get("Wirf zuerst 1 andere Handkarte ab."), 1, 1, piles.DiscardPile);
            _session.Enqueue(new ActionStep(() => Play(piles, card)));
            return;
        }
        Play(piles, card);
    }

    public bool UseItem(CardData item)
    {
        if (!ContinueToNextCard() || !GetItems(_session.CurrentPlayer).Contains(item) || FindItemObstacle(item) != null)
            return false;

        if (_usesLeft.ContainsKey(item))
            _usesLeft[item]--;
        _nextPile = SpecialRule.None;
        _session.PlayCard(item);
        Changed();
        return true;
    }

    // Uses up the action. There is always something to do except when only an attack is allowed.
    public bool SkipAction()
    {
        if (!ContinueToNextCard())
            return false;

        _nextPile = SpecialRule.None;
        _session.SkipAction();
        return true;
    }

    // The effect that let the current player do this decides which card it is.
    public bool PlayFromPile()
    {
        if (!ContinueToNextCard() || !_session.IsNextCardFromPile)
            return false;

        CardPiles piles = this[_session.CurrentPlayer];
        SpecialRule rule = _nextPile;
        _nextPile = SpecialRule.None;
        if (rule == SpecialRule.PlayBestOfThree)
            PlayOneOfThree(piles);
        else if (rule == SpecialRule.PlayFromDiscardPile)
            PlayAndRemove(piles);
        else
            PlayTop(piles, false);
        return true;
    }

    private void PlayTop(CardPiles piles, bool isRemoved) => PlayOrSkip(piles, piles.TakeTop(_random), isRemoved);

    private void PlayOrSkip(CardPiles piles, CardData card, bool isRemoved)
    {
        if (card != null)
            Play(piles, card, isRemoved);
        else
            _session.SkipAction();
    }

    private void PlayOneOfThree(CardPiles piles)
    {
        List<CardData> seen = TakeTop(piles, 3);
        if (seen.Count <= 1)
        {
            PlayOrSkip(piles, seen.FirstOrDefault(), false);
            return;
        }

        CardData card = null;
        _session.Enqueue(new CardSelectionStep(() => new CardSelection
        {
            Player = piles.Player,
            Title = Texts.Get("Oberste Karten des Nachziehstapels"),
            Text = Texts.Get("Welche Karte spielst du?"),
            Cards = seen.ToList(),
            OnChosen = chosen =>
            {
                card = seen[chosen[0]];
                seen.RemoveAt(chosen[0]);
            }
        }));
        _session.Enqueue(new CardSelectionStep(() => new CardSelection
        {
            Player = piles.Player,
            Title = Texts.Get("Zurück auf den Nachziehstapel"),
            Text = Texts.Get("Welche Karten legst du oben auf den Stapel? Die zuerst gewählte liegt ganz oben. Alle anderen kommen nach unten."),
            Cards = seen.ToList(),
            Minimum = 0,
            Maximum = seen.Count,
            IsOrdered = true,
            OnChosen = chosen =>
            {
                piles.DrawPile.InsertRange(0, seen.Where((_, index) => !chosen.Contains(index)));
                PutOnTop(piles, chosen.Select(index => seen[index]));
            }
        }));
        _session.Enqueue(new ActionStep(() => Play(piles, card)));
    }

    // Déjà-Vu
    private void PlayAndRemove(CardPiles piles)
    {
        if (piles.DiscardPile.Count == 0)
        {
            PlayTop(piles, true);
            return;
        }

        CardData card = null;
        bool isTop = false;
        _session.Enqueue(new ChoiceStep(Texts.Get("Ablagestapel oder Nachziehstapel?"), () => Texts.Format($"{piles.Player.DisplayName}: Woher kommt die Karte, die du spielst?"), new[]
        {
            new ChoiceOption(Texts.Get("Ablagestapel")),
            new ChoiceOption(Texts.Get("Nachziehstapel"), () => isTop = true)
        }) { Hero = piles.Player });
        _session.Enqueue(new CardSelectionStep(() => isTop ? null : new CardSelection
        {
            Player = piles.Player,
            Title = Texts.Get("Ablagestapel"),
            Text = Texts.Get("Welche Karte spielst du?"),
            Cards = piles.DiscardPile.ToList(),
            OnChosen = chosen =>
            {
                card = piles.DiscardPile[chosen[0]];
                piles.DiscardPile.RemoveAt(chosen[0]);
            }
        }));
        _session.Enqueue(new ActionStep(() => PlayOrSkip(piles, card ?? piles.TakeTop(_random), true)));
    }

    // Effects may move the played card again, so it is put down first.
    private void Play(CardPiles piles, CardData card, bool isRemoved = false)
    {
        if (card == _slime)
            SlimePile++;
        else if (card.effects.OfType<WardCardEffect>().FirstOrDefault() is WardCardEffect ward)
            piles.Wards.Add((ward.ward, card));
        else if (isRemoved || card.leavesFight)
            piles.Removed.Add(card);
        else
            piles.PlayArea.Add(card);

        _session.PlayCard(card);
        Changed();
    }

    private List<CardData> TakeTop(CardPiles piles, int count)
    {
        var taken = new List<CardData>();
        for (int i = 0; i < count && piles.TakeTop(_random) is CardData card; i++)
            taken.Add(card);
        return taken;
    }

    // The first card ends up on top.
    private static void PutOnTop(CardPiles piles, IEnumerable<CardData> cards) => piles.DrawPile.AddRange(cards.Reverse());

    public void PrepareSpecial(Player player, SpecialRule rule)
    {
        if (!MovesCardsOf(player))
            return;

        CardPiles piles = this[player];
        switch (rule)
        {
            case SpecialRule.PlayBestOfThree:
            case SpecialRule.PlayFromDiscardPile:
                _nextPile = rule;
                break;
            case SpecialRule.SortTopThree:
                List<CardData> top = TakeTop(piles, 3);
                if (top.Count < 2)
                {
                    PutOnTop(piles, top);
                    break;
                }
                _session.EnqueueNext(new CardSelectionStep(() => new CardSelection
                {
                    Player = player,
                    Title = Texts.Get("Oberste Karten des Nachziehstapels"),
                    Text = Texts.Get("Tippt die Karten in der Reihenfolge an, in der sie gezogen werden sollen. Die erste liegt ganz oben."),
                    Cards = top,
                    Minimum = top.Count,
                    Maximum = top.Count,
                    IsOrdered = true,
                    OnChosen = chosen => PutOnTop(piles, chosen.Select(index => top[index]))
                }));
                break;
            case SpecialRule.RecoverLostCards:
                Ask(piles, Texts.Get("Verlorene Karten"), Texts.Get("Welche 2 Karten kommen auf deinen Ablagestapel?"), 2, 2, piles.DiscardPile, piles.Lost);
                break;
        }
        Changed();
    }

    // Lets the hero choose cards that go to another pile. Without a real choice nobody is asked.
    // Outside of a step the question comes last, inside of one it comes next.
    private void Ask(CardPiles piles, string title, string text, int minimum, int maximum, List<CardData> target, List<CardData> source = null,
        Func<CardData, bool> canChoose = null)
    {
        source ??= piles.Hand;
        _session.EnqueueNext(new CardSelectionStep(() =>
        {
            List<CardData> cards = canChoose == null ? source.ToList() : source.Where(canChoose).ToList();
            if (minimum == maximum && cards.Count <= minimum)
            {
                foreach (CardData card in cards)
                    source.Remove(card);
                target.AddRange(cards);
                Changed();
                return null;
            }

            return new CardSelection
            {
                Player = piles.Player,
                Title = title,
                Text = text,
                Cards = cards,
                Minimum = Math.Min(minimum, cards.Count),
                Maximum = Math.Min(maximum, cards.Count),
                OnChosen = chosen =>
                {
                    foreach (int index in chosen)
                        source.Remove(cards[index]);
                    // The last card of a pile is on top.
                    target.AddRange(chosen.Select(index => cards[index]));
                }
            };
        }));
    }

    // Negative: cards go back from the hand to the draw pile.
    public void Draw(Player player, int count)
    {
        if (!MovesCardsOf(player))
        {
            // Everybody reads the message of the card, but only this player has to act.
            if (count != 0)
                _session.EnqueueNext(new MessagePopupStep(player.DisplayName, count > 0
                    ? Texts.Format($"Ziehe {GameText.GetCards(count)} von deinem Stapel.")
                    : Texts.Format($"Lege {GameText.GetCards(-count)} aus der Hand oben auf deinen Nachziehstapel.")));
            return;
        }

        CardPiles piles = this[player];
        if (count >= 0)
            piles.Draw(count, _random);
        else
            Ask(piles, Texts.Get("Zurück auf den Nachziehstapel"), Texts.Format($"Lege {GameText.GetCards(-count)} aus der Hand oben auf deinen Nachziehstapel."), -count, -count, piles.DrawPile);
        Changed();
    }

    void ICardTable.DrawByCard(Player player, Player previousTarget, TargetMode mode, int count) => Draw(player, count);

    // The message of the boss already tells the players with printed cards what to do.
    public void MoveByBoss(Player player, BossCardAction action, int count)
    {
        if (!MovesCardsOf(player))
            return;

        CardPiles piles = this[player];
        switch (action)
        {
            case BossCardAction.DiscardFromHand:
                Ask(piles, Texts.Get("Karten abwerfen"), Texts.Format($"Wirf {GameText.GetCards(count)} ab."), count, count, piles.DiscardPile);
                break;
            case BossCardAction.LoseFromHand:
                Ask(piles, Texts.Get("Karten verlieren"), Texts.Format($"Lege {GameText.GetCards(count)} auf den Stapel „Verloren“."), count, count, piles.Lost);
                break;
            default:
                for (int i = 0; i < count; i++)
                    switch (action)
                    {
                        case BossCardAction.DrawCards: piles.Draw(1, _random); break;
                        case BossCardAction.DiscardFromDrawPile: piles.MoveTop(piles.DiscardPile, _random); break;
                        case BossCardAction.RemoveFromDrawPile: piles.MoveTop(piles.Removed, _random); break;
                        case BossCardAction.LoseFromDrawPile: piles.MoveTop(piles.Lost, _random); break;
                        case BossCardAction.LosePlayedCard: piles.LoseLastPlayedCard(); break;
                    }
                break;
        }
        Changed();
    }

    // Printed slime comes from the box.
    public void GiveSlime(Player player, int count)
    {
        if (!MovesCardsOf(player))
            return;

        for (int i = 0; i < count && SlimePile > 0 && _slime != null; i++, SlimePile--)
            this[player].Hand.Add(_slime);
        Changed();
    }

    // Fire turns over the top card. Null if there is none.
    public CardData RevealTop(Player player)
    {
        CardPiles piles = this[player];
        CardData card = piles.TakeTop(_random);
        if (card != null)
            piles.DrawPile.Add(card);
        Changed();
        return card;
    }

    public void BurnTop(Player player, bool isRemoved)
    {
        if (!MovesCardsOf(player))
            return;

        CardPiles piles = this[player];
        piles.MoveTop(isRemoved ? piles.Removed : piles.DiscardPile, _random);
        Changed();
    }

    public void DiscardUsedWards()
    {
        foreach (CardPiles piles in Seats)
            piles.DiscardUsedWards();
        Changed();
    }

    // Phase 6: played cards are discarded, and so is what exceeds the hand limit. Heroes may also
    // discard more to get new cards. Slime sticks to the hand.
    internal void DropCards()
    {
        foreach (CardPiles piles in Seats)
        {
            piles.DiscardPlayedCards();
            int limit = GetHandLimit(piles.Player), loose = piles.Hand.Count(card => card != _slime);
            int tooMany = Math.Min(loose, Math.Max(0, piles.Hand.Count - limit));
            Ask(piles, Texts.Get("Handkarten abwerfen"), tooMany > 0
                    ? Texts.Format($"Dein Handkartenlimit ist {limit}. Wirf mindestens {GameText.GetCards(tooMany)} ab.")
                    : Texts.Get("Möchtest du Karten abwerfen, um neue zu ziehen?"),
                tooMany, loose, piles.DiscardPile, canChoose: card => card != _slime);
        }
        Changed();
    }

    // Phase 7
    internal void DrawUp()
    {
        foreach (CardPiles piles in Seats)
            piles.Draw(GetHandLimit(piles.Player) - piles.Hand.Count, _random);
        Changed();
    }

    private void Changed() => OnChanged?.Invoke();
}
