using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

public class AvatarPanel : BasePanel
{
    public override string PanelId => "avatar";

    private AvatarData[] _allAvatars;

    // Per-player customization state (index 0 = P1, 1 = P2).
    private readonly AvatarData[] _selectedAvatar = new AvatarData[2];
    private readonly int[]        _layerMask       = new int[2];
    private readonly int[][]      _colorIndices    = new int[2][];
    private readonly float[]      _scale           = { 1f, 1f };
    private int _currentPlayer;

    // Cached UI references.
    private VisualElement _container;
    private ScrollView    _avatarGrid;
    private VisualElement _layerToggles;
    private ScrollView    _colorRegions;
    private Slider        _scaleSlider;
    private Label         _avatarName;
    private Button        _btnPlayer1;
    private Button        _btnPlayer2;

    private void OnEnable()
    {
        _allAvatars = Resources.LoadAll<AvatarData>("Avatars");

        var root = GetComponent<UIDocument>().rootVisualElement;
        _container    = root.Q<VisualElement>("container");
        _avatarGrid   = root.Q<ScrollView>("avatar-grid");
        _layerToggles = root.Q<VisualElement>("layer-toggles");
        _colorRegions = root.Q<ScrollView>("color-regions");
        _scaleSlider  = root.Q<Slider>("slider-scale");
        _avatarName   = root.Q<Label>("avatar-name");
        _btnPlayer1   = root.Q<Button>("btn-player1");
        _btnPlayer2   = root.Q<Button>("btn-player2");

        LoadSavedSelections();
        BuildAvatarGrid();

        _btnPlayer1.clicked += () => { MenuMusic.Instance.PlayClick(); SwitchPlayer(0); };
        _btnPlayer2.clicked += () => { MenuMusic.Instance.PlayClick(); SwitchPlayer(1); };
        root.Q<Button>("btn-back").clicked    += OnBack;
        root.Q<Button>("btn-confirm").clicked += OnConfirm;

        _scaleSlider.RegisterValueChangedCallback(
            evt => _scale[_currentPlayer] = evt.newValue);

        SwitchPlayer(0);
        RegisterButtonAnimations(root);
    }

    protected override IEnumerator OnShow()
    {
        if (_container == null) yield break;
        _container.style.opacity = 0f;
        UIAnimator.SetTranslate(_container, new Vector2(-100f, 0f));
        yield return null;
        yield return UIAnimator.FadeSlideIn(this, _container, new Vector2(-100f, 0f), 0.35f, Ease.OutCubic);
    }

    protected override IEnumerator OnHide()
    {
        if (_container == null) yield break;
        yield return UIAnimator.FadeSlideOut(this, _container, new Vector2(-80f, 0f), 0.22f, Ease.InCubic);
    }

    // ── Initialization ────────────────────────────────────────────────────────

    private void LoadSavedSelections()
    {
        for (int p = 0; p < 2; p++)
        {
            string json = PlayerPrefs.GetString($"avatar_p{p}", "");
            if (!string.IsNullOrEmpty(json))
            {
                var save = JsonUtility.FromJson<AvatarManager.AvatarSaveData>(json);
                _selectedAvatar[p] = AvatarManager.LoadAvatarById(save.avatarId);
                if (_selectedAvatar[p] != null)
                {
                    _layerMask[p]    = save.layerMask;
                    _colorIndices[p] = (save.colorIndices != null && save.colorIndices.Length > 0)
                        ? save.colorIndices
                        : AvatarManager.GetDefaultColorIndices(_selectedAvatar[p]);
                    _scale[p] = save.scale;
                    continue;
                }
            }

            // Fallback: first available avatar.
            if (_allAvatars.Length > 0)
            {
                _selectedAvatar[p]  = _allAvatars[0];
                _layerMask[p]       = AvatarManager.GetDefaultLayerMask(_allAvatars[0]);
                _colorIndices[p]    = AvatarManager.GetDefaultColorIndices(_allAvatars[0]);
                _scale[p]           = _allAvatars[0].defaultScale;
            }
        }
    }

    private void BuildAvatarGrid()
    {
        _avatarGrid.Clear();
        foreach (var avatar in _allAvatars)
        {
            var captured = avatar;
            var card     = new Button { name = "card-" + avatar.avatarId };
            card.AddToClassList("btn");
            card.AddToClassList("avatar-card");

            var thumb = new VisualElement();
            thumb.AddToClassList("avatar-card-thumbnail");
            if (avatar.thumbnail != null)
                thumb.style.backgroundImage = new StyleBackground(avatar.thumbnail);
            card.Add(thumb);

            var label = new Label(avatar.displayName);
            label.AddToClassList("avatar-card-name");
            card.Add(label);

            card.clicked += () => SelectAvatar(captured);
            _avatarGrid.Add(card);
        }
    }

    // ── Player tab switching ──────────────────────────────────────────────────

    private void SwitchPlayer(int playerIndex)
    {
        _currentPlayer = playerIndex;
        _btnPlayer1.EnableInClassList("btn--active", playerIndex == 0);
        _btnPlayer2.EnableInClassList("btn--active", playerIndex == 1);
        RefreshUI();
    }

    // ── Avatar selection ──────────────────────────────────────────────────────

    private void SelectAvatar(AvatarData avatar)
    {
        MenuMusic.Instance.PlayClick();
        _selectedAvatar[_currentPlayer] = avatar;
        _layerMask[_currentPlayer]      = AvatarManager.GetDefaultLayerMask(avatar);
        _colorIndices[_currentPlayer]   = AvatarManager.GetDefaultColorIndices(avatar);
        _scale[_currentPlayer]          = avatar.defaultScale;
        RefreshUI();
    }

    // ── UI refresh ────────────────────────────────────────────────────────────

    private void RefreshUI()
    {
        var avatar = _selectedAvatar[_currentPlayer];
        _avatarName.text   = avatar != null ? avatar.displayName : "—";
        _scaleSlider.value = _scale[_currentPlayer];

        // Highlight the selected avatar card.
        foreach (var card in _avatarGrid.Query<Button>().ToList())
            card.EnableInClassList("btn--active", avatar != null && card.name == "card-" + avatar.avatarId);

        BuildLayerToggles(avatar);
        BuildColorPickers(avatar);
    }

    // Each layer gets a toggle button.
    // Bit i of the mask controls whether layer i is active (1 = on, 0 = off).
    private void BuildLayerToggles(AvatarData avatar)
    {
        _layerToggles.Clear();
        if (avatar?.layerToggles == null) return;

        for (int i = 0; i < avatar.layerToggles.Length; i++)
        {
            int  bit      = i;
            bool isActive = (_layerMask[_currentPlayer] & (1 << bit)) != 0;

            var btn = new Button { text = avatar.layerToggles[i].displayName };
            btn.AddToClassList("btn");
            btn.AddToClassList("avatar-layer-toggle");
            btn.EnableInClassList("btn--active", isActive);

            btn.clicked += () =>
            {
                MenuMusic.Instance.PlayClick();
                _layerMask[_currentPlayer] ^= (1 << bit);
                btn.EnableInClassList("btn--active", (_layerMask[_currentPlayer] & (1 << bit)) != 0);
            };

            _layerToggles.Add(btn);
        }
    }

    // Each color region shows a row of color swatches.
    private void BuildColorPickers(AvatarData avatar)
    {
        _colorRegions.Clear();
        if (avatar?.colorRegions == null) return;

        for (int r = 0; r < avatar.colorRegions.Length; r++)
        {
            int regionIdx = r;
            var region    = avatar.colorRegions[r];
            if (region.palette == null || region.palette.Length == 0) continue;

            var row = new VisualElement();
            row.AddToClassList("avatar-color-row");

            var regionLabel = new Label(region.regionName);
            regionLabel.AddToClassList("avatar-color-label");
            row.Add(regionLabel);

            var swatchRow = new VisualElement();
            swatchRow.AddToClassList("avatar-color-swatches");

            for (int c = 0; c < region.palette.Length; c++)
            {
                int   colorIdx = c;
                Color color    = region.palette[c];

                var swatch = new Button();
                swatch.AddToClassList("avatar-swatch");
                swatch.style.backgroundColor = new StyleColor(color);

                bool isSelected = _colorIndices[_currentPlayer] != null
                    && regionIdx < _colorIndices[_currentPlayer].Length
                    && _colorIndices[_currentPlayer][regionIdx] == colorIdx;
                swatch.EnableInClassList("avatar-swatch--selected", isSelected);

                var capturedSwatchRow = swatchRow;
                swatch.clicked += () =>
                {
                    MenuMusic.Instance.PlayClick();
                    EnsureColorIndicesSize(regionIdx + 1);
                    _colorIndices[_currentPlayer][regionIdx] = colorIdx;

                    foreach (var s in capturedSwatchRow.Children())
                        s.RemoveFromClassList("avatar-swatch--selected");
                    swatch.AddToClassList("avatar-swatch--selected");
                };

                swatchRow.Add(swatch);
            }

            row.Add(swatchRow);
            _colorRegions.Add(row);
        }
    }

    private void EnsureColorIndicesSize(int minSize)
    {
        var current = _colorIndices[_currentPlayer];
        if (current != null && current.Length >= minSize) return;

        var newArr = new int[minSize];
        if (current != null)
            System.Array.Copy(current, newArr, current.Length);
        _colorIndices[_currentPlayer] = newArr;
    }

    // ── Footer actions ────────────────────────────────────────────────────────

    private void OnBack()
    {
        MenuMusic.Instance.PlayClick();
        UIManager.Instance.GoBack();
    }

    private void OnConfirm()
    {
        MenuMusic.Instance.PlayClick();
        int playerCount = GameSessionManager.Instance.Config.playerCount;
        for (int p = 0; p < Mathf.Max(1, playerCount); p++)
        {
            if (_selectedAvatar[p] == null) continue;
            AvatarManager.SaveToPrefs(
                p,
                _selectedAvatar[p],
                _layerMask[p],
                _colorIndices[p] ?? AvatarManager.GetDefaultColorIndices(_selectedAvatar[p]),
                _scale[p]);
        }
        UIManager.Instance.GoBack();
    }
}
