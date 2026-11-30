using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;
using SlopCo.Art;
using SlopCo.Core;
using SlopCo.Gameplay;
using SlopCo.Networking;

namespace SlopCo.UI
{
    /// <summary>
    /// The end-of-run card — the screenshot streamers post and the natural clip end-point. Shows during
    /// Payout (DAY N SURVIVED / SHORT) and GameOver (FIRED), reading already-replicated cash/quota plus
    /// the <see cref="RunStats"/> tally. On the terminal FIRED card it also surfaces two actions —
    /// Restart (host-only) and Return-to-Title — wired to the existing engine paths
    /// (<see cref="RoundManager.RequestStartRpc"/> / <see cref="Networking.NetworkSessionManager.Leave"/>),
    /// so a fired player can play again or bail out without hunting for the lobby controls.
    /// Panel-root visibility is owned by <see cref="UIManager"/> (LobbyUI.cs:77 pattern) — this component
    /// only ever drives its own content and child buttons.
    /// </summary>
    public sealed class ResultsUI : MonoBehaviour
    {
        [SerializeField] private Text titleText;
        [SerializeField] private Text bodyText;
        [Header("Game-over actions (shown only on FIRED)")]
        [SerializeField] private Button restartButton;  // host-only
        [SerializeField] private Button menuButton;      // return to title
        [Header("Share (shown on every card)")]
        [SerializeField] private Button shareButton;    // capture PNG + open folder
        [SerializeField] private Button copyButton;     // copy brag text to clipboard
        [SerializeField] private Text shareStatus;      // tiny "Saved ✓" / "Copied ✓" toast
        [SerializeField] private ShareCapture shareCapture;
        [Header("Art (optional — GameArt pictures; the text stays as it is)")]
        [Tooltip("FIRED / DELIVERED rubber stamp, a Card child placed just past the end of the title text.")]
        [SerializeField] private Image stamp;
        [Tooltip("Body children shown left of the grade, new-record, crew-rank and MVP lines.")]
        [SerializeField] private Image gradeBadge;
        [SerializeField] private Image recordBadge;
        [SerializeField] private Image rankBadge;
        [SerializeField] private Image haulerBadge;
        [SerializeField] private Image butterBadge;

        /// <summary>Gap between the end of the title text and the stamp, and the stamp's lift above the title's centre.</summary>
        public const float StampGap = 12f, StampRise = 26f;

        // Snapshot of the currently-shown card, captured at the end of Show() for the share/copy actions.
        private string _shareSummary = "";
        private string _gradeLetter = "";
        private bool _crewAwarded;   // crew XP is banked once per run (on GameOver), reset when a new run starts
        private bool _metaBanked;    // ditto for the permanent-upgrade wallet (MetaUpgrades.Deposit)
        private int _metaCredited;   // what that deposit actually credited, so a re-shown card repeats it
        private RoundPhase _shown = (RoundPhase)255;   // sentinel — never a real phase, forces first sync

        private void Awake()
        {
            if (restartButton != null) restartButton.onClick.AddListener(OnRestart);
            if (menuButton != null) menuButton.onClick.AddListener(OnReturnToTitle);
            if (shareButton != null) shareButton.onClick.AddListener(OnShare);
            if (copyButton != null) copyButton.onClick.AddListener(OnCopy);
        }

        private void OnEnable()
        {
            RoundManager.OnPhaseChanged += HandlePhase;
            SetButtons(false);
        }

        private void OnDisable()
        {
            RoundManager.OnPhaseChanged -= HandlePhase;
        }

        // RPC path: keeps the low-latency stinger timing (ScreenShake/BestRecords) that Show() fires.
        private void HandlePhase(RoundPhase phase) => SyncPhase(phase);

        // Polling path: late-join + shutdown fallback — reads the replicated Phase live every frame.
        private void Update()
        {
            var rm = ServiceLocator.Get<RoundManager>();
            SyncPhase(rm != null ? rm.Phase.Value : RoundPhase.Lobby);
        }

        // Single entry point for both paths; the _shown sentinel guards against Show()/reset re-running
        // twice for the same phase (RPC + polling can both land the same value).
        private void SyncPhase(RoundPhase phase)
        {
            if (phase == _shown) return;
            _shown = phase;

            if (phase == RoundPhase.Payout || phase == RoundPhase.GameOver)
            {
                Show(phase);
            }
            else
            {
                SetButtons(false);
                _crewAwarded = false; // a new run is under way — allow the next GameOver to bank crew XP
                _metaBanked = false;  // …and the next run's earnings into the permanent-upgrade wallet
                _metaCredited = 0;
            }
        }

        private void Show(RoundPhase phase)
        {
            var quota = ServiceLocator.Get<QuotaSystem>();
            var round = ServiceLocator.Get<RoundManager>();
            var stats = ServiceLocator.Get<RunStats>();

            int cash = quota != null ? quota.Cash.Value : 0;
            int target = quota != null ? quota.Quota.Value : 0;
            int day = round != null ? round.RoundNumber.Value : 0;
            bool met = cash >= target;

            if (titleText != null)
            {
                if (phase == RoundPhase.GameOver)
                {
                    titleText.text = Localization.Get("phase.gameover"); // "FIRED." — reuse existing key
                    titleText.color = UITheme.Danger;
                }
                else
                {
                    titleText.text = Localization.Get(met ? "res.day.survived" : "res.day.short")
                        .Replace("{day}", day.ToString());
                    titleText.color = met ? UITheme.Success : UITheme.Warning;
                }
            }

            GameArt art = GameArt.Current;
            PlaceStamp(art == null ? null : phase == RoundPhase.GameOver ? art.stampFired : met ? art.stampDelivered : null);

            if (bodyText != null)
            {
                string b = Localization.Get("res.cashquota")
                               .Replace("{cash}", cash.ToString())
                               .Replace("{quota}", target.ToString()) + "\n\n";
                if (stats != null)
                {
                    b += Localization.Get("res.deliveries")
                             .Replace("{count}", stats.DeliveryCount.ToString())
                             .Replace("{total}", stats.TotalDelivered.ToString()) + "\n";
                    b += Localization.Get("res.destroyed").Replace("{val}", stats.TotalDestroyed.ToString()) + "\n";
                    b += Localization.Get("res.smash").Replace("{val}", stats.BiggestSmash.ToString());
                    if (stats.BestCombo >= 2)
                        b += "\n" + Localization.Get("res.bestchain").Replace("{chain}", stats.BestCombo.ToString());
                }

                // --- Personal records: the cross-run "beat your best, one more run" hook ---
                int chain = stats != null ? stats.BestCombo : 0;
                int prevDay = BestRecords.BestDay, prevCash = BestRecords.BestCash, prevChain = BestRecords.BestChain;
                // A survived-day record only counts a day you actually cleared (Payout + quota met) —
                // never the day a detonation/shortfall ended the run.
                bool newDay   = (phase == RoundPhase.Payout && met) && BestRecords.SubmitDay(day);
                bool newCash  = BestRecords.SubmitCash(cash);
                bool newChain = chain >= 2 && BestRecords.SubmitChain(chain);

                // --- Chaos Rating: fold the run into one shareable grade + auto-headline ---
                // Show() fires every Payout, so this is a *running* grade (cumulative RunStats); the final
                // FIRED card is the run's verdict = the screenshot. SubmitGrade is a monotonic raise.
                bool survived = (phase == RoundPhase.Payout) && met;
                var verdict = RunGrade.Evaluate(
                    stats != null ? stats.DeliveryCount  : 0,
                    stats != null ? stats.TotalDelivered : 0,
                    stats != null ? stats.TotalDestroyed : 0,
                    stats != null ? stats.BiggestSmash   : 0,
                    chain, day, survived);
                int prevGrade = BestRecords.BestGrade;                 // read before submit (records pattern)
                bool newGrade = BestRecords.SubmitGrade((int)verdict.Grade);

                // First-ever run (no prior record) saves silently — no "NEW RECORD" spam when everything beats zero.
                bool flourishDay   = newDay   && prevDay   > 0;
                bool flourishCash  = newCash  && prevCash  > 0;
                bool flourishChain = newChain && prevChain > 0;
                bool flourishGrade = newGrade && prevGrade != BestRecords.NoGrade;
                bool flourish = flourishDay || flourishCash || flourishChain || flourishGrade;

                b += "\n\n— " + Localization.Get("res.records") + " —";
                b += "\n" + Localization.Get("res.best.day").Replace("{day}", BestRecords.BestDay.ToString());
                if (BestRecords.BestCash  > 0)  b += "     " + Localization.Get("res.best.cash").Replace("{cash}", BestRecords.BestCash.ToString());
                if (BestRecords.BestChain >= 2) b += "     " + Localization.Get("res.bestchain").Replace("{chain}", BestRecords.BestChain.ToString());
                // Survived but didn't beat the record yet? Dangle the carrot to pull "one more run".
                if (phase == RoundPhase.Payout && met && !newDay && prevDay > day)
                    b += "\n" + Localization.Get("res.record.togo")
                             .Replace("{best}", prevDay.ToString())
                             .Replace("{gap}", (prevDay - day).ToString());

                // Chaos Rating block — the big screenshot badge + auto-generated punchline.
                b += "\n\n— " + Localization.Get("grade.title") + " —";
                b += $"\n{UITheme.Size(UITheme.FontH2, $"<color={UITheme.GradeHex((int)verdict.Grade)}><b>{RunGrade.Letter(verdict.Grade)}</b></color>")}   {BuildHeadline(verdict.Flavor, stats, day)}";
                int gradeEnd = b.Length;   // line ends for the badges placed once the body is final
                int recordEnd = -1, rankEnd = -1, haulerEnd = -1, butterEnd = -1, rankTier = 0;

                if (flourish)
                {
                    string what = flourishGrade ? Localization.Get("res.what.rank").Replace("{letter}", RunGrade.Letter(verdict.Grade))
                                : flourishDay   ? Localization.Get("res.what.day").Replace("{day}", day.ToString())
                                : flourishCash  ? $"${cash}"   // pure number — no translation needed
                                :                 Localization.Get("res.what.chain").Replace("{chain}", chain.ToString());
                    b += $"\n<color={UITheme.GoldHex}><b>{Localization.Get("res.newrecord").Replace("{what}", what)}</b></color>";
                    recordEnd = b.Length;
                    if (titleText != null) titleText.color = UITheme.Gold; // gold overrides the phase tint — 4/255 drift fixed (design.md §5.5)
                    ScreenShake.Add(UIMotion.ShakeRecord);          // static global punch — no wiring needed
                    BestRecords.RaiseNewRecord();   // GameAudio plays the record stinger
                }

                // --- Crew Rank: bank this run's score once (on the terminal FIRED card) + show the tier ---
                if (phase == RoundPhase.GameOver)
                {
                    bool rankUp = false;
                    if (!_crewAwarded) { _crewAwarded = true; rankUp = CrewRank.AddRun(verdict.Score); }
                    int tier = CrewRank.Tier;
                    int toNext = CrewRankMath.XpToNext(CrewRank.Xp);
                    b += "\n\n— " + Localization.Get("crew.title") + " —";
                    b += "\n" + Localization.Get("crew.line")
                             .Replace("{rank}", (tier + 1).ToString())
                             .Replace("{name}", Localization.Get("rank." + tier));
                    rankEnd = b.Length;
                    rankTier = tier;
                    b += "\n" + UITheme.Size(UITheme.FontCaption, toNext > 0
                            ? Localization.Get("crew.progress").Replace("{run}", verdict.Score.ToString()).Replace("{tonext}", toNext.ToString())
                            : Localization.Get("crew.maxed").Replace("{run}", verdict.Score.ToString()));
                    if (rankUp)
                    {
                        b += $"\n<color={UITheme.GoldHex}><b>" + Localization.Get("crew.rankup").Replace("{name}", Localization.Get("rank." + tier)) + "</b></color>";
                        ScreenShake.Add(UIMotion.ShakeRecord);
                        BestRecords.RaiseNewRecord(); // reuse the record stinger for the rank-up moment
                    }

                    // --- Permanent upgrades: bank what this run EARNED, once, on the terminal card ---
                    // TotalDelivered (every payout the crew took all run), not QuotaSystem.Cash: cash is
                    // zeroed by EscalateQuota on each cleared day, so banking it would pay out only the
                    // partial day the crew got fired on — the better the run, the smaller the reward.
                    // Local and per-player by design (MetaUpgrades §remarks): each crew member banks the
                    // same run into their own savings and spends their own Pay Bonus level on it.
                    if (!_metaBanked)
                    {
                        _metaBanked = true;
                        _metaCredited = MetaUpgrades.Deposit(stats != null ? stats.TotalDelivered : 0);
                    }
                    b += "\n" + Localization.Get("res.banked")
                                    .Replace("{amount}", _metaCredited.ToString())
                                    .Replace("{bank}", MetaUpgrades.Bank.ToString());
                }

                // --- Crew MVP: per-player glory/shame (co-op replay hook). Hidden below 2 participants
                // so a solo run never shows a trivial self-award. Tinted with each winner's team color
                // (matches their in-world tint + voice indicator) so "who" reads at a glance. ---
                var board = ServiceLocator.Get<PlayerScoreboard>();
                if (board != null)
                {
                    var tallies = board.Snapshot();
                    if (MvpAward.ParticipantCount(tallies) >= 2)
                    {
                        ulong mvp = MvpAward.TopDeliverer(tallies);
                        ulong butter = MvpAward.TopDestroyer(tallies);
                        b += "\n\n— " + Localization.Get("mvp.title") + " —";
                        if (mvp != 0)
                        {
                            b += "\n" + ColorizeForPlayer(mvp, Localization.Get("mvp.hauler").Replace("{val}", board.DeliveredBy(mvp).ToString()));
                            haulerEnd = b.Length;
                        }
                        if (butter != 0)
                        {
                            b += "\n" + ColorizeForPlayer(butter, Localization.Get("mvp.butter").Replace("{val}", board.DestroyedBy(butter).ToString()));
                            butterEnd = b.Length;
                        }
                    }
                }

                bodyText.text = b;
                TextLineBadge.Place(bodyText, gradeBadge, GameArt.Grade((int)verdict.Grade), gradeEnd);
                TextLineBadge.Place(bodyText, recordBadge, art != null && recordEnd > 0 ? art.hudRecord : null, recordEnd);
                TextLineBadge.Place(bodyText, rankBadge, rankEnd > 0 ? GameArt.Rank(rankTier) : null, rankEnd);
                TextLineBadge.Place(bodyText, haulerBadge, art != null && haulerEnd > 0 ? art.mvpHauler : null, haulerEnd);
                TextLineBadge.Place(bodyText, butterBadge, art != null && butterEnd > 0 ? art.mvpButterfingers : null, butterEnd);

                // Snapshot for SHARE/COPY — plain-text brag (no rich tags) + the grade letter for the filename.
                _gradeLetter = RunGrade.Letter(verdict.Grade);
                _shareSummary = ShareText.Build(_gradeLetter, BuildHeadline(verdict.Flavor, stats, day),
                    day, cash, stats != null ? stats.DeliveryCount : 0, BestRecords.BestDay, BestRecords.BestChain);
            }

            // Action buttons only make sense on the terminal FIRED card; Payout auto-advances to the next day.
            bool gameOver = phase == RoundPhase.GameOver;
            var nm = NetworkManager.Singleton;
            bool isHost = nm != null && nm.IsListening && nm.IsServer;
            if (restartButton != null) restartButton.gameObject.SetActive(gameOver && isHost);
            if (menuButton != null) menuButton.gameObject.SetActive(gameOver);

            // SHARE/COPY make sense on every shown card (Payout + FIRED) — the screenshot moment is the point.
            if (shareButton != null) shareButton.gameObject.SetActive(true);
            if (copyButton != null) copyButton.gameObject.SetActive(true);
            if (shareStatus != null) shareStatus.text = "";
        }

        // Rubber stamp just past the end of the (centred) title text, so it never covers the translated words.
        private void PlaceStamp(Sprite sprite)
        {
            if (stamp == null) return;
            stamp.sprite = sprite;
            stamp.enabled = sprite != null && titleText != null;
            if (!stamp.enabled) return;
            RectTransform title = titleText.rectTransform, rt = stamp.rectTransform;
            rt.anchorMin = title.anchorMin;
            rt.anchorMax = title.anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = title.anchoredPosition + StampOffset(titleText.preferredWidth, rt.sizeDelta);
        }

        /// <summary>Stamp centre relative to the title's centre for a title text this wide.</summary>
        public static Vector2 StampOffset(float titleWidth, Vector2 stampSize)
            => new Vector2(titleWidth * 0.5f + StampGap + stampSize.x * 0.5f, StampRise);

        // carrierId (player NetworkObjectId) → rich-text line tinted with that player's team color, so the
        // MVP/Butterfingers winner reads at a glance (same palette as the in-world tint + voice indicator).
        // Falls back to white when the player object isn't currently spawned (despawn / late-join edge).
        private static string ColorizeForPlayer(ulong carrierId, string text)
        {
            Color c = Color.white;
            var nm = NetworkManager.Singleton;
            if (nm != null && nm.SpawnManager != null &&
                nm.SpawnManager.SpawnedObjects.TryGetValue(carrierId, out var obj) && obj != null)
            {
                var pc = obj.GetComponent<SlopCo.Player.PlayerController>();
                if (pc != null) c = pc.CurrentColor;
            }
            return $"<color=#{ColorUtility.ToHtmlStringRGB(c)}><b>{text}</b></color>";
        }

        // Flavor → localized headline template with {token} substitution. Missing key/token falls back
        // safely (Localization.Get returns the key; absent tokens are simply not replaced).
        private static string BuildHeadline(RunFlavor f, RunStats s, int day)
        {
            string key = f switch
            {
                RunFlavor.Chainmaster => "grade.flavor.chain",
                RunFlavor.Demolisher  => "grade.flavor.demo",
                RunFlavor.Survivor    => "grade.flavor.survive",
                RunFlavor.Hustler     => "grade.flavor.hustle",
                _                     => "grade.flavor.rookie",
            };
            string t = Localization.Get(key);
            int deliveries = s != null ? s.DeliveryCount  : 0;
            int delivered  = s != null ? s.TotalDelivered : 0;
            int destroyed  = s != null ? s.TotalDestroyed : 0;
            int chain      = s != null ? s.BestCombo      : 0;
            return t.Replace("{day}", day.ToString())
                    .Replace("{deliveries}", deliveries.ToString())
                    .Replace("{delivered}", delivered.ToString())
                    .Replace("{destroyed}", destroyed.ToString())
                    .Replace("{chain}", chain.ToString());
        }

        private void SetButtons(bool on)
        {
            if (restartButton != null) restartButton.gameObject.SetActive(on);
            if (menuButton != null) menuButton.gameObject.SetActive(on);
            if (shareButton != null) shareButton.gameObject.SetActive(on);
            if (copyButton != null) copyButton.gameObject.SetActive(on);
        }

        // SHARE — capture the card to a PNG and open the Clips folder; flash the result on the status label.
        private void OnShare()
        {
            if (shareCapture == null) return;
            if (shareStatus != null) shareStatus.text = "…";
            shareCapture.CaptureAndOpen(_gradeLetter, ok =>
            {
                if (shareStatus != null) shareStatus.text = Localization.Get(ok ? "share.saved" : "share.failed");
            });
        }

        // COPY — drop the plain-text brag onto the clipboard (no rich tags), then confirm on the status label.
        private void OnCopy()
        {
            bool ok = ShareCapture.CopyToClipboard(_shareSummary);
            if (shareStatus != null) shareStatus.text = Localization.Get(ok ? "share.copied" : "share.failed");
        }

        // Host only: the button is shown to the host alone, and RequestStartRpc carries InvokePermission.Server, which
        // would throw on a client — so a stray client click is checked here and does nothing.
        private void OnRestart()
        {
            var nm = NetworkManager.Singleton;
            if (nm != null && nm.IsServer) ServiceLocator.Get<RoundManager>()?.RequestStartRpc();
        }

        // Leave() disconnects only this peer. Panel-root hiding is UIManager's job (it polls connected/phase
        // every frame); content reset is our polling Update()/SyncPhase() picking up rm == null → Lobby.
        private void OnReturnToTitle()
        {
            SetButtons(false);
            ServiceLocator.Get<NetworkSessionManager>()?.Leave();
        }
    }
}
