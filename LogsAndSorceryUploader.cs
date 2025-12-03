using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using ThunderRoad;
using UnityEngine;
using UnityEngine.Networking;
using Random = System.Random;

namespace LogsAndSorcery;

public class LogsAndSorceryUploader : ThunderScript
{
    private static bool isLoaded = false;
    public static string token;
    public override void ScriptLoaded(ModManager.ModData modData)
    {
        base.ScriptLoaded(modData);
        Debug.Log("[L&S] Logs and Sorcery Uploader loaded.");
        IngameDebugConsole.DebugLogConsole.AddCommand("uploadlog", "Upload your log file to Logs & Sorcery", UploadLog);
        // GameManager.local.StartCoroutine(Authenticate());
    }

    public static ModOptionParameter[] buttonValues = [new ModOptionBool("UPLOAD", false), new ModOptionBool("UPLOAD", true)];

    [ModOption(""), ModOptionButton, ModOptionValues(nameof(buttonValues))]
    public static void UploadLog(bool _)
    {
        if (!isLoaded)
        {
            isLoaded = true;
            return;
        }
        UploadLog();
    }

    public static void UploadLog()
    {
        GameManager.local.StartCoroutine(UploadLogRoutine());
    }
    public static IEnumerator UploadLogRoutine()
    {
        var stream = File.Open(Application.consoleLogPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        var name = RandomString(6);
        var array = new byte[stream.Length];
        var task = stream.ReadAsync(array, 0, (int)stream.Length);
        yield return task;
        List<IMultipartFormSection> form =
        [
            // new MultipartFormDataSection("json", $"{{\"name\":\"{name}.log\",\"contentType\":\"application/octet-stream\"}}", "application/json"),
            new MultipartFormFileSection("file", array, name + ".log", "application/octet-stream")
        ];
        
        var request = UnityWebRequest.Post($"https://firebasestorage.googleapis.com/v0/b/logs-and-sorcery.firebasestorage.app/o?name={name}.log", form);
        // var request = UnityWebRequest.Post($"https://logs-and-sorcery.firebasestorage.app.storage.googleapis.com/{name}.log", form);
        // request.SetRequestHeader("Authorization", token);
            
        // huehuehue
        request.certificateHandler = new ForceAcceptAll();

        yield return request.SendWebRequest();
        
        if (request.result is not UnityWebRequest.Result.Success)
        {
            Debug.Log(
                $"[L&S] Could not upload log with code {name}. Error {request.responseCode}: {request.error}");
            DisplayMessage.instance.ShowMessage(new DisplayMessage.MessageData(
                $"[L&S] Log upload failed with error {request.responseCode}, please try again.", 10000));
        }
        else
        {
            Debug.Log($"[L&S] Uploaded log with code {name}.");
            DisplayMessage.instance.ShowMessage(new DisplayMessage.MessageData($"Your Log Code:\n{name}", 10000));
        }
    }

    private static readonly Random random = new Random();
    
    private static string RandomString(int length)
    {
        const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ123456789";
        return new string(Enumerable.Repeat(chars, length)
            .Select(s => s[random.Next(s.Length)]).ToArray());
    }
}
    
// lmao
public class ForceAcceptAll : CertificateHandler
{
    protected override bool ValidateCertificate(byte[] certificateData)
    {
        return true;
    }
}