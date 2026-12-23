using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace ColumnWeaver.NET.CLI.Streaming
{
    /// <summary>
    /// Forward-only streaming reader for JSON arrays, JSON Lines (NDJSON), and single JSON objects.
    /// Reads and yields records one at a time, keeping memory consumption proportional to the size of
    /// the single in-flight record rather than the total size of the input stream.
    /// </summary>
    public static class JsonStreamReader
    {
        public static IEnumerable<JObject> ReadRecords(TextReader reader)
        {
            if (reader == null) throw new ArgumentNullException(nameof(reader));

            var jsonReader = new JsonTextReader(reader)
            {
                CloseInput = false,
                SupportMultipleContent = true
            };

            while (jsonReader.Read())
            {
                if (jsonReader.TokenType == JsonToken.Comment)
                    continue;

                if (jsonReader.TokenType == JsonToken.StartArray)
                {
                    while (jsonReader.Read())
                    {
                        if (jsonReader.TokenType == JsonToken.Comment)
                            continue;

                        if (jsonReader.TokenType == JsonToken.EndArray)
                            break;

                        if (jsonReader.TokenType == JsonToken.StartObject)
                        {
                            var obj = JObject.Load(jsonReader);
                            yield return obj;
                        }
                        else
                        {
                            throw new JsonException(
                                $"Expected JSON object inside array, but encountered {jsonReader.TokenType} " +
                                $"at line {jsonReader.LineNumber}, position {jsonReader.LinePosition}.");
                        }
                    }
                }
                else if (jsonReader.TokenType == JsonToken.StartObject)
                {
                    var obj = JObject.Load(jsonReader);
                    yield return obj;
                }
                else if (jsonReader.TokenType == JsonToken.None || jsonReader.TokenType == JsonToken.Null)
                {
                    continue;
                }
                else
                {
                    throw new JsonException(
                        $"Expected JSON object or array, but encountered {jsonReader.TokenType} " +
                        $"at line {jsonReader.LineNumber}, position {jsonReader.LinePosition}.");
                }
            }
        }
    }
}
