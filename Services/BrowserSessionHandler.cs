using Microsoft.JSInterop;
using Newtonsoft.Json;
using Supabase.Gotrue;
using Supabase.Gotrue.Interfaces;

namespace Lipad.Services;

public class BrowserSessionHandler : IGotrueSessionPersistence<Session>
{
    private const string SessionKey = "lipad_supabase_session";
    private readonly IJSInProcessRuntime _js;

    public BrowserSessionHandler(IJSRuntime jsRuntime)
    {
        _js = (IJSInProcessRuntime)jsRuntime;
    }

    public void SaveSession(Session session)
    {
        var json = JsonConvert.SerializeObject(session);
        _js.InvokeVoid("localStorage.setItem", SessionKey, json);
    }

    public void DestroySession()
    {
        _js.InvokeVoid("localStorage.removeItem", SessionKey);
    }

    public Session? LoadSession()
    {
        try
        {
            var json = _js.Invoke<string?>("localStorage.getItem", SessionKey);
            if (string.IsNullOrWhiteSpace(json))
                return null;

            return JsonConvert.DeserializeObject<Session>(json);
        }
        catch
        {
            return null;
        }
    }
}