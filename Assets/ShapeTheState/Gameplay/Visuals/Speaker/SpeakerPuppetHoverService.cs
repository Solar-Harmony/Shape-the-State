using System.Threading;
using Cysharp.Threading.Tasks;
using ShapeTheState.Gameplay.Dialogue.Sequence;
using UnityEngine;

namespace ShapeTheState.Gameplay.Visuals;

public class SpeakerPuppetHoverService
{
    private float _hoverIntensity;
    private bool _isFadingOut;
    private CancellationTokenSource _hoverCts;
    private SpeakerHoverConfig _config;
    
    public Vector2 PositionOffset { get; private set; }
    public Quaternion RotationOffset { get; private set; }
    
    public void Start(SpeakerHoverConfig config)
    {
        Cancel();
        if (!config.Enabled)
            return;
        
        _config = config;
        _hoverIntensity = 0f;
        _isFadingOut = false;
        _hoverCts = new CancellationTokenSource();
        HoverLoop(_hoverCts.Token).Forget();
    }

    public async UniTask SettleAsync()
    {
        if (_hoverCts == null)
            return;

        _isFadingOut = true;
        await UniTask.WaitUntil(() => _hoverCts == null || _hoverIntensity <= 0f);
        Cancel();
    }

    public void Cancel()
    {
        if (_hoverCts == null)
            return;

        _hoverCts.Cancel();
        _hoverCts.Dispose();
        _hoverCts = null;

        PositionOffset = Vector2.zero;
        RotationOffset = Quaternion.identity;
    }

    private async UniTaskVoid HoverLoop(CancellationToken ct)
    {
        float elapsed = 0f;

        while (!ct.IsCancellationRequested)
        {
            elapsed += Time.deltaTime;

            float target = _isFadingOut ? 0f : 1f;
            _hoverIntensity = Mathf.MoveTowards(_hoverIntensity, target, Time.deltaTime / _config.SettleDurationSecs);

            float yOffset = Mathf.Sin(elapsed * _config.Frequency * Mathf.PI * 2f) * _config.Amplitude * _hoverIntensity;
            float sway = Mathf.Sin(elapsed * _config.SwayFrequency * Mathf.PI * 2f) * _config.SwayAngle * _hoverIntensity;

            PositionOffset = new Vector2(0f, yOffset);
            RotationOffset = Quaternion.Euler(0f, 0f, sway);
            
            await UniTask.Yield(PlayerLoopTiming.Update, ct);
        }
    }
}