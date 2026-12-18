// Copyright 2024 Deepgram .NET SDK contributors. All Rights Reserved.
// Use of this source code is governed by a MIT license that can be found in the LICENSE file.
// SPDX-License-Identifier: MIT

using Deepgram.Models.Speak.v1.REST;
using Deepgram.Models.Authenticate.v1;
using Deepgram.Clients.Interfaces.v1;
using Deepgram.Abstractions.v1;
using System.Globalization;

namespace Deepgram.Clients.Speak.v1.REST;

/// <summary>
/// Implements version 1 of the Speak Client.
/// </summary>
/// <param name="apiKey">Required DeepgramApiKey</param>
/// <param name="deepgramClientOptions"><see cref="DeepgramHttpClientOptions"/> for HttpClient Configuration</param>
public class Client(string? apiKey = null, IDeepgramClientOptions? deepgramClientOptions = null, string? httpId = null)
    : AbstractRestClient(apiKey, deepgramClientOptions, httpId), ISpeakRESTAudioStreamClient
{
    #region NoneCallBacks
    /// <summary>
    /// Speaks a file using the provided stream
    /// </summary>
    /// <param name="source">file is the form of a stream <see cref="Stream"/></param>
    /// <param name="speakSchema">Options for the transcription <see cref="SpeakSchema"/></param>
    /// <returns><see cref="SyncResponse"/></returns>
    public async Task<SyncResponse> ToStream(TextSource source, SpeakSchema? speakSchema, CancellationTokenSource? cancellationToken = default,
        Dictionary<string, string>? addons = null, Dictionary<string, string>? headers = null)
    {
        Log.Verbose("SpeakRESTClient.ToStream", "ENTER");
        Log.Information("ToStream", $"source: {source}");
        Log.Information("ToStream", $"analyzeSchema:\n{speakSchema}");

        VerifyNoCallBack(nameof(ToStream), speakSchema);

        List<string> keys = new List<string> {
            Constants.ContentType,
            Constants.RequestId,
            Constants.ModelUUID,
            Constants.ModelName,
            Constants.CharCount,
            Constants.TransferEncoding,
            Constants.Date,
        };

        var uri = GetUri(_options, $"{UriSegments.SPEAK}");
        var localFileResult = await PostRetrieveLocalFileAsync<TextSource, SpeakSchema, LocalFileWithMetadata>(
            uri, speakSchema, source, keys, cancellationToken, addons, headers
            );

        SyncResponse response = new SyncResponse();

        // build up the response object
        foreach (var item in localFileResult.Metadata)
        {
            var key = item.Key.ToLower();

            switch (key)
            {
                case Constants.ContentType:
                    response.ContentType = item.Value;
                    break;
                case Constants.RequestId:
                    response.RequestId = item.Value;
                    break;
                case Constants.ModelUUID:
                    response.ModelUUID = item.Value;
                    break;
                case Constants.ModelName:
                    response.ModelName = item.Value;
                    break;
                case Constants.CharCount:
                    response.Characters = int.Parse(item.Value);
                    break;
                case Constants.TransferEncoding:
                    response.TransferEncoding = item.Value;
                    break;
                case Constants.Date:
                    response.Date = DateTime.Parse(item.Value);
                    break;
                default:
                    Log.Error("ToStream", $"Unknown metadata key: {key}");  
                    break;
            }
        }

        Log.Information("ToStream", $"{uri} Succeeded");
        Log.Debug("ToStream", $"response: {response}");
        Log.Verbose("SpeakRESTClient.ToStream", "LEAVE");

        // add stream to response
        response.Stream = localFileResult.Content;

        return response;
    }

    /// <summary>
    /// Speaks the text and returns the audio as it arrives, instead of after the whole clip is made.
    /// <see cref="ToStream"/> returns once the clip is complete.
    /// </summary>
    /// <param name="source">The text to speak <see cref="TextSource"/></param>
    /// <param name="speakSchema">Options for the speech <see cref="SpeakSchema"/></param>
    /// <param name="cancellationToken">
    /// Bounds the wait for the response to start (30 seconds when null). It does not bound how long the audio
    /// takes to arrive: pass a token to the read calls on <see cref="SpeakStreamResponse.Stream"/> for that.
    /// </param>
    /// <returns>
    /// A <see cref="SpeakStreamResponse"/> to read audio from. Dispose it to release the connection.
    /// </returns>
    public async Task<SpeakStreamResponse> ToAudioStream(TextSource source, SpeakSchema? speakSchema, CancellationTokenSource? cancellationToken = default,
        Dictionary<string, string>? addons = null, Dictionary<string, string>? headers = null)
    {
        Log.Verbose("SpeakRESTClient.ToAudioStream", "ENTER");
        Log.Information("ToAudioStream", $"source: {source}");
        Log.Information("ToAudioStream", $"speakSchema:\n{speakSchema}");

        VerifyNoCallBack(nameof(ToAudioStream), speakSchema);

        List<string> keys = new List<string> {
            Constants.ContentType,
            Constants.RequestId,
            Constants.ModelUUID,
            Constants.ModelName,
            Constants.CharCount,
            Constants.TransferEncoding,
            Constants.Date,
        };

        var uri = GetUri(_options, $"{UriSegments.SPEAK}");
        var streamed = await PostRetrieveStreamAsync<TextSource, SpeakSchema>(
            uri, speakSchema, source, keys, cancellationToken, addons, headers
            ).ConfigureAwait(false);

        var response = new SpeakStreamResponse(streamed.Content, streamed);
        foreach (var item in streamed.Metadata)
        {
            switch (item.Key.ToLowerInvariant())
            {
                case Constants.ContentType:
                    // the helper reports a missing content type as an empty string
                    response.ContentType = string.IsNullOrEmpty(item.Value) ? null : item.Value;
                    break;
                case Constants.RequestId:
                    response.RequestId = item.Value;
                    break;
                case Constants.ModelUUID:
                    response.ModelUUID = item.Value;
                    break;
                case Constants.ModelName:
                    response.ModelName = item.Value;
                    break;
                case Constants.CharCount:
                    // a server that is not Deepgram's can send anything here
                    if (int.TryParse(item.Value, out var characters))
                    {
                        response.Characters = characters;
                    }
                    break;
                case Constants.TransferEncoding:
                    response.TransferEncoding = item.Value;
                    break;
                case Constants.Date:
                    if (DateTime.TryParse(item.Value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                    {
                        response.Date = date;
                    }
                    break;
            }
        }

        Log.Information("ToAudioStream", $"{uri} Succeeded");
        Log.Verbose("SpeakRESTClient.ToAudioStream", "LEAVE");

        return response;
    }

    public async Task<SyncResponse> ToFile(TextSource source, string filename, SpeakSchema? speakSchema, CancellationTokenSource? cancellationToken = default,
        Dictionary<string, string>? addons = null, Dictionary<string, string>? headers = null)
    {
        Log.Verbose("SpeakRESTClient.ToFile", "ENTER");
        Log.Information("ToFile", $"filename: {filename}");

        var response = await ToStream(source, speakSchema, cancellationToken, addons, headers);

        // save the file
        response.Filename = filename;
        using (BinaryWriter writer = new BinaryWriter(File.Open(filename, FileMode.Create)))
        {
            writer.Write(response.Stream.ToArray());
        }

        // clear the stream
        response.Stream = null;

        Log.Verbose("SpeakRESTClient.ToFile", "LEAVE");

        return response;
    }
    #endregion

    #region  CallBack Methods
    /// <summary>
    /// Speaks a file using the provided byte array and providing a CallBack
    /// </summary>
    /// <param name="source">file is the form of a byte[]</param>  
    /// <param name="callBack">CallBack url</param>    
    /// <param name="speakSchema">Options for the transcription<see cref="SpeakSchema"></param>
    /// <returns><see cref="AsyncResponse"/></returns>
    public async Task<AsyncResponse> StreamCallBack(TextSource source, string? callBack, SpeakSchema? speakSchema, CancellationTokenSource? cancellationToken = default,
        Dictionary<string, string>? addons = null, Dictionary<string, string>? headers = null)
    {
        Log.Verbose("SpeakRESTClient.StreamCallBack", "ENTER");
        Log.Information("StreamCallBack", $"source: {source}");
        Log.Information("StreamCallBack", $"callBack: {callBack}");
        Log.Information("StreamCallBack", $"speakSchema:\n{speakSchema}");

        VerifyOneCallBackSet(nameof(StreamCallBack), callBack, speakSchema);
        if (callBack != null)
        {
            speakSchema ??= new SpeakSchema();
            speakSchema.CallBack = callBack;
        }

        var uri = GetUri(_options, $"{UriSegments.SPEAK}");
        var result = await PostAsync<TextSource, SpeakSchema, AsyncResponse>(uri, speakSchema, source, cancellationToken, addons, headers);

        Log.Information("StreamCallBack", $"{uri} Succeeded");
        Log.Debug("StreamCallBack", $"result: {result}");
        Log.Verbose("SpeakRESTClient.StreamCallBack", "LEAVE");

        return result;
    }
    #endregion

    #region CallbackChecks
    private void VerifyNoCallBack(string method, SpeakSchema? speakSchema)
    {
        Log.Debug("VerifyNoCallBack", $"method: {method}");

        if (speakSchema != null && speakSchema.CallBack != null)
        {
            var exStr = $"CallBack cannot be provided as schema option to a synchronous transcription when calling {method}. Use {nameof(StreamCallBack)}";
            Log.Error("VerifyNoCallBack", $"Exception: {exStr}");
            throw new ArgumentException(exStr);
        }
    }

    private void VerifyOneCallBackSet(string method, string? callBack, SpeakSchema? speakSchema)
    {
        Log.Debug("VerifyOneCallBackSet", $"method: {method}");

        if (speakSchema?.CallBack == null && callBack == null)
        {
            //check if no CallBack set in either callBack parameter or AnalyzeSchema
            var exStr = $"Either provide a CallBack url or set SpeakSchema.CallBack. Use {nameof(ToStream)}";
            Log.Error("VerifyNoCallBack", $"Exception: {exStr}");
            throw new ArgumentException(exStr);
        }
        else if (!string.IsNullOrEmpty(speakSchema?.CallBack) && !string.IsNullOrEmpty(callBack))
        {
            //check that only one CallBack is set in either callBack parameter or AnalyzeSchema
            var exStr = "CallBack should be set in either the CallBack parameter or SpeakSchema.CallBack not in both.";
            Log.Error("VerifyNoCallBack", $"Exceptions: {exStr}");
            throw new ArgumentException(exStr);
        }
    }
    #endregion 
}
