using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;
using ShapeTheState.Gameplay.Character;
using ShapeTheState.Gameplay.Visuals;
using ShapeTheState.Utils;
using Zenject;

namespace ShapeTheState.Gameplay.Input;

public class KingdomViewModeService : MonoBehaviour
{
    [SerializeField] private GameObject _throneRoom;
    [SerializeField] private GameObject _kingdomVisuals;
    [SerializeField] private SpriteRenderer[] _sprites;
    [SerializeField] private UIDocument[] _worldUI;

    [Inject]
    private KingdomViewModeServiceConfig _config;

    [Inject]
    private ViewportAnchorService _viewportAnchors;

    private bool _isInThroneRoom;
    private bool _isTransitioning;

    private float[] _spriteOriginalAlphas;
    
    private void Start()
    {
        _spriteOriginalAlphas = new float[_sprites.Length];
        for (int i = 0; i < _sprites.Length; i++)
            _spriteOriginalAlphas[i] = _sprites[i].color.a;
        
        _isInThroneRoom = true;
    }

    public void HandleScrollInput(Vector2 scroll)
    {
        if (_isTransitioning)
            return;
        
        if (scroll.y > 0f)
            EnterKingdomView();
        else if (scroll.y < 0f)
            EnterThroneRoom();
    }

    public void EnterThroneRoom()
    {
        EnterThroneRoomAsync().Forget();
    }

    public void EnterKingdomView()
    {
        EnterKingdomViewAsync().Forget();
    }
    
    public async UniTask EnterKingdomViewAsync()
    {
        if (!_isInThroneRoom || _isTransitioning)
            return;
        
        _isInThroneRoom = false;
        await TransitionAsync(_config.ThroneRoomScaleFactor, _config.KingdomScaleFactor, 1f, 0f);
    }

    public async UniTask EnterThroneRoomAsync()
    {
        if (_isInThroneRoom || _isTransitioning)
            return;
        
        _isInThroneRoom = true;
        await TransitionAsync(1f, 1f, 0f, 1f);
    }

    public void Toggle()
    {
        if (_isTransitioning)
            return;
        if (_isInThroneRoom)
            EnterKingdomView();
        else
            EnterThroneRoom();
    }

    private async UniTask TransitionAsync(float throneRoomScale, float kingdomScale, float startAlpha, float targetAlpha)
    {
        _isTransitioning = true;
        _viewportAnchors.SetAnchoringEnabled(false);

        Vector3 throneRoomStart = _throneRoom.transform.localScale;
        Vector3 throneRoomTarget = Vector3.one * throneRoomScale;
        Vector3 kingdomStart = _kingdomVisuals.transform.localScale;
        Vector3 kingdomTarget = Vector3.one * kingdomScale;

        await TweenUtils.TweenAsync(_config.TransitionDuration, t =>
        {
            _throneRoom.transform.localScale = Vector3.Lerp(throneRoomStart, throneRoomTarget, t);
            _kingdomVisuals.transform.localScale = Vector3.Lerp(kingdomStart, kingdomTarget, t);
            SetPositionScale(Mathf.Lerp(throneRoomStart.x, throneRoomTarget.x, t));
            ApplyFade(Mathf.Lerp(startAlpha, targetAlpha, t));
        }, this.GetCancellationTokenOnDestroy());

        _isTransitioning = false;
        _viewportAnchors.SetAnchoringEnabled(_isInThroneRoom);
    }

    private void SetPositionScale(float scale)
    {
        // foreach (var snapper in _edgeSnappers)
        //     snapper.PositionScale = scale;
    }

    private void ApplyFade(float alpha)
    {
        for (int i = 0; i < _sprites.Length; i++)
        {
            Color c = _sprites[i].color;
            c.a = _spriteOriginalAlphas[i] * alpha;
            _sprites[i].color = c;
        }

        foreach (var ui in _worldUI)
        {
            if (ui != null)
                ui.rootVisualElement.style.opacity = alpha;
        }
    }
}
