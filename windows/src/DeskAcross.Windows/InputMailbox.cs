namespace DeskAcross.Windows;

internal enum CommandKind { Move, Button, Scroll, Key, Text, Leave }
internal sealed record InputCommand(CommandKind Kind, float X = 0, float Y = 0, int Code = 0, bool Down = false, int Meta = 0, string? Text = null, int Generation = 0, DeskAcross.Core.DeviceSession? Target = null, TaskCompletionSource? Completion = null, int ShortcutId = 0, bool ShortcutStart = false);

internal sealed class InputMailbox(TimeSpan moveInterval = default, TimeProvider? time = null) : IDisposable
{
    private readonly TimeSpan moveInterval = moveInterval;
    private readonly TimeProvider time = time ?? TimeProvider.System;
    private readonly LinkedList<InputCommand> commands = new();
    private readonly SemaphoreSlim available = new(0);
    private CancellationTokenSource? moveWait;
    private bool hasSentMove;
    private long lastMoveTimestamp;

    public void Add(InputCommand command)
    {
        lock (commands)
        {
            if (command.Kind == CommandKind.Move && commands.Last?.Value is { Kind: CommandKind.Move } last && last.Generation == command.Generation)
            {
                commands.Last.Value = last with { X = last.X + command.X, Y = last.Y + command.Y };
                return;
            }
            commands.AddLast(command);
            if (command.Kind != CommandKind.Move || commands.Count > 1) CancelMoveWaitLocked();
            available.Release();
        }
    }

    public async Task<InputCommand> TakeAsync(CancellationToken ct)
    {
        await available.WaitAsync(ct).ConfigureAwait(false);
        CancellationTokenSource? wait = null;
        TimeSpan delay = TimeSpan.Zero;
        lock (commands)
        {
            if (moveInterval > TimeSpan.Zero && hasSentMove && commands.Count == 1 && commands.First!.Value.Kind == CommandKind.Move)
            {
                delay = moveInterval - time.GetElapsedTime(lastMoveTimestamp);
                if (delay > TimeSpan.Zero)
                {
                    wait = CancellationTokenSource.CreateLinkedTokenSource(ct);
                    moveWait = wait;
                }
            }
        }
        if (wait is not null)
        {
            try { await Task.Delay(delay, time, wait.Token).ConfigureAwait(false); }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested) { }
            finally
            {
                lock (commands) { if (ReferenceEquals(moveWait, wait)) moveWait = null; }
                wait.Dispose();
            }
        }
        lock (commands)
        {
            var result = commands.First!.Value;
            commands.RemoveFirst();
            if (result.Kind == CommandKind.Move)
            {
                lastMoveTimestamp = time.GetTimestamp();
                hasSentMove = true;
            }
            else
            {
                hasSentMove = false;
            }
            return result;
        }
    }

    private void CancelMoveWaitLocked()
    {
        if (moveWait is null) return;
        try { moveWait.Cancel(); }
        catch (ObjectDisposedException) { }
    }

    public void Dispose()
    {
        lock (commands) CancelMoveWaitLocked();
        available.Dispose();
    }
}
