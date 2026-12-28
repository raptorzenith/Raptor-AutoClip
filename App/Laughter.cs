using Microsoft.ML.OnnxRuntime;
using System.Security.Cryptography;

namespace AutoClip;

public sealed class Laughter : IDisposable
{
    public const string Hash = "1510041DCE24A2E9E84EC546807AC408AE496DA6D1ED41BC3CCBA649623F8E19";
    public static string Model => Path.Combine(AppContext.BaseDirectory, "tools", "yamnet.onnx");
    readonly InferenceSession session;
    readonly string input;
    readonly string output;

    public Laughter(string path)
    {
        byte[] bytes = File.ReadAllBytes(path);
        if (Convert.ToHexString(SHA256.HashData(bytes)) != Hash)
            throw new InvalidDataException("YAMNet · SHA-256");
        Environment.SetEnvironmentVariable("ORT_DISABLE_TELEMETRY", "1");
        OrtEnv.Instance().DisableTelemetryEvents();
        using var options = new SessionOptions { IntraOpNumThreads = 2, InterOpNumThreads = 1 };
        session = new InferenceSession(bytes, options);
        input = session.InputMetadata.Single().Key;
        output = session.OutputMetadata.Single(x => x.Value.Dimensions.Last() == 521).Key;
    }

    public float[] Detect(byte[] pcm, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (pcm.Length == 0) return [];
        var samples = new float[pcm.Length / 2];
        for (int i = 0; i < samples.Length; i++) samples[i] = BitConverter.ToInt16(pcm, 2 * i) / 32768f;
        using var tensor = OrtValue.CreateTensorValueFromMemory(samples, new long[] { samples.Length });
        using var options = new RunOptions();
        using var registration = ct.Register(() => options.Terminate = true);
        try
        {
            using var values = session.Run(options, new[] { input }, new[] { tensor }, new[] { output });
            var scores = values.First().GetTensorDataAsSpan<float>();
            var result = new float[scores.Length / 521];
            for (int i = 0; i < result.Length; i++)
                for (int category = 13; category <= 18; category++)
                    result[i] = Math.Max(result[i], scores[i * 521 + category]);
            return result;
        }
        catch (OnnxRuntimeException) when (ct.IsCancellationRequested) { throw new OperationCanceledException(ct); }
    }
    public void Dispose() => session.Dispose();
}
