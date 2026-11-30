
using System.Diagnostics;
using PapaiNoelN3.Core;

namespace PapaiNoelN3.Simulations;

public static class IdealSantaSimulation
{
    private static readonly object StateLock = new();

    public static async Task<TimeSpan> RunAsync(bool showReport = true)
    {
        if (showReport)
        {
            Console.WriteLine("\n--- SOLUÇÃO IDEAL: PAPAI NOEL COM SEMAPHOREslim ---");
            Console.WriteLine("As renas têm prioridade e os elfos são atendidos em grupos de 3.");
        }

        Logger.Reset();

        var timer = Stopwatch.StartNew();

        // Semáforos de sinalização.
        using var santaSignal = new SemaphoreSlim(0);
        using var reindeerRelease = new SemaphoreSlim(0);

        // Fila dos elfos aguardando atendimento.
        var waitingElves = new Queue<(int Id, TaskCompletionSource<bool> Completion)>();

        // Contadores compartilhados.
        int reindeerReturned = 0;
        int reindeerServed = 0;
        int elvesServed = 0;
        int groupsServed = 0;
        int maxWaiting = 0;
        int elvesFinished = 0;

        bool santaDeparted = false;

        // Exibe os logs somente quando solicitado.
        void Log(string author, string message)
        {
            if (showReport)
                Logger.Log(author, message);
        }

        // Task do Papai Noel.
        async Task SantaTask()
        {
            while (true)
            {
                // Dorme até receber um sinal.
                await santaSignal.WaitAsync();

                var group = new List<(int Id, TaskCompletionSource<bool> Completion)>();
                var abandonedElves = new List<TaskCompletionSource<bool>>();

                bool depart = false;

                lock (StateLock)
                {
                    // PRIORIDADE 1: todas as 9 renas chegaram.
                    if (reindeerReturned == SimulationConfig.ReindeerCount)
                    {
                        santaDeparted = true;
                        reindeerServed = SimulationConfig.ReindeerCount;

                        while (waitingElves.Count > 0)
                        {
                            abandonedElves.Add(waitingElves.Dequeue().Completion);
                        }

                        depart = true;
                    }
                    // PRIORIDADE 2: atender um grupo de 3 elfos.
                    else if (waitingElves.Count >= SimulationConfig.ElfGroupSize)
                    {
                        for (int i = 0; i < SimulationConfig.ElfGroupSize; i++)
                        {
                            group.Add(waitingElves.Dequeue());
                        }

                        elvesServed += SimulationConfig.ElfGroupSize;
                        groupsServed++;

                        // Se já houver outro grupo completo,
                        // sinaliza novamente o Papai Noel.
                        if (waitingElves.Count >= SimulationConfig.ElfGroupSize)
                        {
                            santaSignal.Release();
                        }
                    }
                }

                if (depart)
                {
                    foreach (var elf in abandonedElves)
                    {
                        elf.TrySetResult(false);
                    }

                    Log("Papai Noel", "As 9 renas chegaram! Prioridade para a viagem de Natal.");

                    // Libera as 9 renas.
                    reindeerRelease.Release(SimulationConfig.ReindeerCount);

                    break;
                }

                if (group.Count > 0)
                {
                    Log("Papai Noel", $"Atendendo grupo de 3 elfos. Total atendido: {elvesServed}");

                    foreach (var elf in group)
                    {
                        elf.Completion.TrySetResult(true);
                    }
                }
            }
        }

        // Task das 9 renas.
        Task[] reindeerTasks = Enumerable.Range(1, SimulationConfig.ReindeerCount)
            .Select(async id =>
            {
                await Logger.RandomDelayAsync();

                int total;

                lock (StateLock)
                {
                    reindeerReturned++;
                    total = reindeerReturned;

                    // A nona rena acorda o Papai Noel.
                    if (reindeerReturned == SimulationConfig.ReindeerCount)
                    {
                        santaSignal.Release();
                    }
                }

                Log($"Rena {id}", $"Retornou ({total}/{SimulationConfig.ReindeerCount})");

                // Aguarda o Papai Noel liberar a viagem.
                await reindeerRelease.WaitAsync();

                Log($"Rena {id}", "Liberada para a viagem de Natal.");
            })
            .ToArray();

        // Task dos 10 elfos.
        Task[] elfTasks = Enumerable.Range(1, SimulationConfig.ElfCount)
            .Select(async id =>
            {
                await Logger.RandomDelayAsync();

                var completion = new TaskCompletionSource<bool>(
                    TaskCreationOptions.RunContinuationsAsynchronously
                );

                bool admitted = false;

                lock (StateLock)
                {
                    if (!santaDeparted)
                    {
                        waitingElves.Enqueue((id, completion));

                        maxWaiting = Math.Max(maxWaiting, waitingElves.Count);

                        admitted = true;

                        Log($"Elfo {id}", $"Aguardando atendimento. Fila: {waitingElves.Count}");

                        // A cada grupo completo, acorda o Papai Noel.
                        if (waitingElves.Count == SimulationConfig.ElfGroupSize)
                        {
                            santaSignal.Release();
                        }
                    }
                }

                if (admitted)
                {
                    bool served = await completion.Task;

                    if (served)
                    {
                        Log($"Elfo {id}", "Recebeu atendimento.");
                    }
                    else
                    {
                        Log($"Elfo {id}", "Não recebeu atendimento: Papai Noel partiu com as renas.");
                    }
                }
                else
                {
                    Log($"Elfo {id}", "Chegou após a partida do Papai Noel.");
                }

                lock (StateLock)
                {
                    elvesFinished++;
                }
            })
            .ToArray();

        // Inicia o Papai Noel.
        Task santaTask = SantaTask();

        // Aguarda todos os participantes.
        await Task.WhenAll(reindeerTasks);
        await Task.WhenAll(elfTasks);
        await santaTask;

        timer.Stop();

        // Três verificações automáticas.
        bool check1 =
            reindeerReturned == SimulationConfig.ReindeerCount &&
            reindeerServed == SimulationConfig.ReindeerCount;

        bool check2 =
            elvesServed % SimulationConfig.ElfGroupSize == 0 &&
            elvesServed <= SimulationConfig.ElfCount &&
            groupsServed == elvesServed / SimulationConfig.ElfGroupSize;

        bool check3 =
            elvesFinished == SimulationConfig.ElfCount;

        if (showReport)
        {
            Console.WriteLine("\n========== RELATÓRIO · PAPAI NOEL ==========");
            Console.WriteLine("Solução: IDEAL (SemaphoreSlim + lock)");
            Console.WriteLine($"Renas que retornaram ........ {reindeerReturned}");
            Console.WriteLine($"Renas liberadas ............. {reindeerServed}");
            Console.WriteLine($"Elfos atendidos ............. {elvesServed}");
            Console.WriteLine($"Grupos de elfos atendidos ... {groupsServed}");
            Console.WriteLine($"Maior fila observada ........ {maxWaiting}");
            Console.WriteLine($"Elfos que finalizaram ....... {elvesFinished}");
            Console.WriteLine($"Elfos não atendidos ......... {SimulationConfig.ElfCount - elvesServed}");
            Console.WriteLine($"Tempo total ................. {timer.Elapsed.TotalMilliseconds:F2} ms");

            Console.WriteLine("\n===== VERIFICAÇÕES AUTOMÁTICAS =====");

            Console.WriteLine(check1
                ? "[OK] As 9 renas retornaram e foram liberadas."
                : "[ERRO] Nem todas as renas foram liberadas.");

            Console.WriteLine(check2
                ? "[OK] Os elfos foram atendidos somente em grupos de 3."
                : "[ERRO] Houve inconsistência no atendimento dos elfos.");

            Console.WriteLine(check3
                ? "[OK] As 10 Tasks dos elfos foram finalizadas."
                : "[ERRO] Existem Tasks de elfos pendentes.");
        }

        return timer.Elapsed;
    }
}
