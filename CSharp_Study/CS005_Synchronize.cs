using System;
using System.Diagnostics;

// 작성자 : 양사무엘
// 작성일자 : 2026-12-14
// 공부 주제 : 동기화 기법
// 목표 : 뮤텍스 락, 세마포, 모니터 동기화 기법을 정확하게 이해하기

class CS005_Synchronize
{
    static async Task Main()
    {
        // await TestMutexLock();
        // await TestSemaphore();
        await TestMonitorMutex();
    }


    static async Task TestMutexLock()
    {
        Stopwatch watch = new Stopwatch();
        watch.Start();
        Console.WriteLine($"[PreTestMutexLockThread]: {Environment.CurrentManagedThreadId}");

        MutexLock mutexLock = new MutexLock();
        Task task1 = Task.Run(() => MutexLockTask(mutexLock));
        Task task2 = Task.Run(() => MutexLockTask(mutexLock));
        await Task.WhenAll(task1, task2);

        watch.Stop();
        Console.WriteLine($"a = {mutexLock.a} / time = {watch.ElapsedMilliseconds}");
        Console.WriteLine($"[PostTestMutexLockThread]: {Environment.CurrentManagedThreadId}");
    }

    static void MutexLockTask(MutexLock mutex)
    {
        Console.WriteLine($"[CurThread]: {Environment.CurrentManagedThreadId}");
        for (int i = 0; i < 100000; i++)
        {
            mutex.MutexAdd();
            // mutex.Add();
        }
    }

    static async Task TestSemaphore()
    {
        var printers = new SemaphoreSlim(2);   // S = 2

        Task[] tasks = Enumerable.Range(1, 5).Select(id => Task.Run(async () =>
        {
            Console.WriteLine($"[작업 {id}] 대기 시작 (S = {printers.CurrentCount})");
            await printers.WaitAsync();        // wait(S): S를 1 줄이고, 0 미만이 될 상황이면 대기
            try
            {
                Console.WriteLine($"[작업 {id}] 인쇄 시작 (스레드 {Environment.CurrentManagedThreadId})");
                await Task.Delay(500);         // 인쇄하는 시간
                Console.WriteLine($"[작업 {id}] 인쇄 끝");
            }
            finally
            {
                printers.Release();            // signal(S): S를 1 늘리고, 기다리는 작업이 있으면 깨움
            }
        })).ToArray();

        await Task.WhenAll(tasks);
    }

    static async Task TestMonitorMutex()
    {
        Stopwatch watch = Stopwatch.StartNew();
        MonitorCounter counter = new MonitorCounter();

        Task task1 = Task.Run(() => { for (int i = 0; i < 100000; i++) counter.Add(); });
        Task task2 = Task.Run(() => { for (int i = 0; i < 100000; i++) counter.Add(); });
        await Task.WhenAll(task1, task2);

        watch.Stop();
        Console.WriteLine($"a = {counter.Value} / time = {watch.ElapsedMilliseconds}");
    }
}

public class MutexLock
{
    public int a = 0;
    int isLock = 0;


    public void MutexAdd()
    {
        // Acquire
        while (Interlocked.CompareExchange(ref isLock, 1, 0) != 0)
        {
            // 바쁜 대기
        }

        a++;

        // Release
        Volatile.Write(ref isLock, 0);
    }

    public void Add()
    {
        a++;
    }
}

public class MonitorCounter
{
    private readonly object _gate = new();
    private int _a = 0;                    // 공유 자원 (밖에서 접근 불가)

    public void Add()                      // 인터페이스
    {
        lock (_gate)                       // 모니터 진입 → 퇴장은 자동
        {
            _a++;
        }
    }

    public int Value
    {
        get { lock (_gate) return _a; }
    }
}