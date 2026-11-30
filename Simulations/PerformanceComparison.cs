
using PapaiNoelN3.Core;

namespace PapaiNoelN3.Simulations;

public static class PerformanceComparison
{
    public static async Task RunAsync()
    {
        Console.WriteLine("\n=== COMPARAÇÃO DE DESEMPENHO ===");

        Console.WriteLine("Executando Ingênua 2...");
        TimeSpan naive = await NaiveBusyWaitSimulation.RunAsync(showReport: false);

        Console.WriteLine("\nExecutando Solução Ideal...");
        TimeSpan ideal = await IdealSantaSimulation.RunAsync(showReport: false);

        Console.WriteLine("\n===== RESULTADO DA COMPARAÇÃO =====");

        Console.WriteLine(
            $"Ingênua 2 (espera ocupada): {naive.TotalMilliseconds:F2} ms"
        );

        Console.WriteLine(
            $"Ideal (semáforos):          {ideal.TotalMilliseconds:F2} ms"
        );

        Console.WriteLine(
            "\nObservação: o tempo total não mede sozinho o consumo de CPU."
        );

        Console.WriteLine(
            "A espera ocupada consulta repetidamente os contadores, enquanto os semáforos permitem aguardar sinais sem essa consulta contínua."
        );
    }
}
