using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace DocumentExtractor.Core.NER
{
    public sealed class OnnxNerSession : IDisposable
    {
        private readonly InferenceSession _session;

        public OnnxNerSession()
        {
            var modelPath = Path.Combine(
                AppContext.BaseDirectory,
                "Models",
                "resume_ner_bert_v2.onnx"
            );

            if (!File.Exists(modelPath))
                throw new FileNotFoundException("ONNX model not found", modelPath);

            _session = new InferenceSession(modelPath);
        }

        public float[,,] Run(
            long[] inputIds,
            long[] attentionMask,
            long[] tokenTypeIds)
        {
            var inputs = new List<NamedOnnxValue>
            {
                NamedOnnxValue.CreateFromTensor(
                    "input_ids",
                    new DenseTensor<long>(inputIds, new[] { 1, inputIds.Length })),

                NamedOnnxValue.CreateFromTensor(
                    "attention_mask",
                    new DenseTensor<long>(attentionMask, new[] { 1, attentionMask.Length })),

                NamedOnnxValue.CreateFromTensor(
                    "token_type_ids",
                    new DenseTensor<long>(tokenTypeIds, new[] { 1, tokenTypeIds.Length }))
            };

            using var results = _session.Run(inputs);
            var outputTensor = results.First().AsTensor<float>();
            
            // Reshape flat array to 3D array [batch, seq, labels]
            var dimensions = outputTensor.Dimensions; // e.g., [1, 24, 25]
            var result = new float[dimensions[0], dimensions[1], dimensions[2]];
            
            var buffer = outputTensor.ToArray();
            int index = 0;
            for (int i = 0; i < dimensions[0]; i++)
                for (int j = 0; j < dimensions[1]; j++)
                    for (int k = 0; k < dimensions[2]; k++)
                        result[i, j, k] = buffer[index++];

            return result;
        }

        public void Dispose() => _session.Dispose();
    }
}
