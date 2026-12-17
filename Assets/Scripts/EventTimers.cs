using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 특수 이벤트(#79)가 쓰는 시간 기준 타이머 모음. 게임 시간(<see cref="GameManager"/>가 플레이 중일 때만 <see cref="Tick"/>)으로 흐르므로
/// 판매 중·일시정지·조각 드래그처럼 시간이 멈출 때는 함께 멈춘다. 판이 끝나면(다시 시작·모드 선택·타이틀) 모두 지운다 (<see cref="Clear"/>).
/// </summary>
/// <remarks>
/// 이벤트 하나가 발생 간격·소나기 간격·생쥐 3초·예열 시간 같은 시간을 재는 데 쓴다.
/// 콜백 안에서 새 타이머를 걸거나 취소해도 된다 (같은 Tick에서 새 타이머는 다음 Tick부터 흐른다).
/// 이벤트가 하나도 없는 판에서는 타이머가 비어 있어 Tick이 아무것도 하지 않는다.
/// </remarks>
public class EventTimers
{
    private class Entry
    {
        public int id;
        public float remaining;
        public float interval;   // 0이면 한 번만, 아니면 이 간격으로 반복
        public Action callback;
    }

    private readonly List<Entry> entries = new List<Entry>();
    private readonly List<Entry> due = new List<Entry>();
    private int nextId = 1;

    /// <summary>지금 걸려 있는 타이머 수.</summary>
    public int Count => entries.Count;

    /// <summary>delay 게임 초 뒤에 한 번 부른다. 취소용 번호(1부터)를 돌려준다.</summary>
    public int After(float delay, Action callback) => Add(delay, 0f, callback);

    /// <summary>first 게임 초 뒤에 처음, 그 뒤로 interval마다 반복해 부른다. 취소하거나 지우기 전까지 계속.</summary>
    public int Every(float interval, float first, Action callback) => Add(first, Mathf.Max(interval, 0.001f), callback);

    /// <summary>타이머를 취소한다. 이미 불렸거나 없는 번호면 false.</summary>
    public bool Cancel(int id)
    {
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i].id != id) continue;
            entries.RemoveAt(i);
            return true;
        }
        return false;
    }

    /// <summary>타이머가 아직 걸려 있는지.</summary>
    public bool IsActive(int id)
    {
        foreach (var e in entries) if (e.id == id) return true;
        return false;
    }

    /// <summary>남은 게임 시간(초). 걸려 있지 않으면 -1.</summary>
    public float RemainingOf(int id)
    {
        foreach (var e in entries) if (e.id == id) return e.remaining;
        return -1f;
    }

    /// <summary>
    /// 걸려 있는 타이머의 남은 시간을 seconds만큼 줄인다 (풀무 같은 앞당기기). 0 밑으로는 내려가지 않고, 다음 Tick에서 불린다.
    /// 걸려 있지 않으면 false.
    /// </summary>
    public bool Reduce(int id, float seconds)
    {
        foreach (var e in entries)
        {
            if (e.id != id) continue;
            e.remaining = Mathf.Max(0f, e.remaining - seconds);
            return true;
        }
        return false;
    }

    /// <summary>모두 지운다 (판이 끝날 때).</summary>
    public void Clear() => entries.Clear();

    /// <summary>게임 시간 dt초를 흘린다. 시간이 다 된 타이머의 콜백을 건 순서대로 부른다.</summary>
    public void Tick(float dt)
    {
        if (entries.Count == 0) return;

        due.Clear();
        foreach (var e in entries)
        {
            e.remaining -= dt;
            if (e.remaining <= 0f) due.Add(e);
        }

        foreach (var e in due)
        {
            // 앞선 콜백이 이 타이머를 취소했을 수 있다.
            if (!entries.Contains(e)) continue;
            if (e.interval > 0f) e.remaining += e.interval;
            else entries.Remove(e);
            e.callback?.Invoke();
        }
        due.Clear();
    }

    private int Add(float delay, float interval, Action callback)
    {
        var entry = new Entry { id = nextId++, remaining = Mathf.Max(delay, 0f), interval = interval, callback = callback };
        entries.Add(entry);
        return entry.id;
    }

}
