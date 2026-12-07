#include <stdint.h>
#include <windows.h>
#include "exports.h"
#include "export_names.h"

/* DllMain only sets DOTNET_STARTUP_HOOKS. It does not write a file or load
   winmm: that runs under the loader lock. Export stubs in stubs.asm call
   prepare_and_get, which logs once and returns the same-named function from
   C:\Windows\System32\winmm.dll. */

static HINSTANCE g_self;
static volatile LONG g_logged;
static HMODULE g_real;
static FARPROC g_slots[WINMM_EXPORT_COUNT];

typedef int32_t (__cdecl *hostfxr_initialize_for_runtime_config_fn)(
    const wchar_t *runtime_config_path,
    const void *parameters,
    void **host_context_handle);
typedef int32_t (__cdecl *hostfxr_get_runtime_delegate_fn)(
    void *host_context_handle,
    int type,
    void **delegate);
typedef int32_t (__cdecl *hostfxr_close_fn)(void *host_context_handle);
typedef int (__stdcall *load_assembly_and_get_function_pointer_fn)(
    const wchar_t *assembly_path,
    const wchar_t *type_name,
    const wchar_t *method_name,
    const wchar_t *delegate_type_name,
    void *reserved,
    void **delegate);
typedef void (__stdcall *startup_hook_fn)(void);

/* hostfxr.h: hdt_load_assembly_and_get_function_pointer. 0 and 1 and 2 are the
   successful initialize codes, including Success_HostAlreadyInitialized. */
#define HDT_LOAD_ASSEMBLY_AND_GET_FUNCTION_POINTER 5

static void append_proxy_line(const char *text) {
    WCHAR path[MAX_PATH];
    WCHAR *slash;
    DWORD n;
    DWORD wrote;
    HANDLE file;
    size_t len;

    n = GetModuleFileNameW(g_self, path, MAX_PATH);
    if (n == 0 || n >= MAX_PATH || text == NULL) {
        return;
    }
    slash = NULL;
    for (WCHAR *p = path; *p != L'\0'; ++p) {
        if (*p == L'\\' || *p == L'/') {
            slash = p;
        }
    }
    if (slash == NULL || (size_t)(slash - path) + 10 >= MAX_PATH) {
        return;
    }
    lstrcpyW(slash + 1, L"proxy.log");

    len = 0;
    while (text[len] != '\0') {
        len++;
    }
    file = CreateFileW(path, FILE_APPEND_DATA, FILE_SHARE_READ | FILE_SHARE_WRITE,
                       NULL, OPEN_ALWAYS, FILE_ATTRIBUTE_NORMAL, NULL);
    if (file == INVALID_HANDLE_VALUE) {
        return;
    }
    WriteFile(file, text, (DWORD)len, &wrote, NULL);
    CloseHandle(file);
}

static void append_labeled_code(const char *label, int32_t rc) {
    char buf[160];
    char *out = buf;
    const char *s;
    unsigned value = (unsigned)rc;
    int i;

    for (s = label; *s != '\0' && out - buf < 120; ++s) {
        *out++ = *s;
    }
    *out++ = ' ';
    *out++ = '0';
    *out++ = 'x';
    for (i = 7; i >= 0; --i) {
        unsigned nibble = (value >> (i * 4)) & 0xF;
        *out++ = (char)(nibble < 10 ? '0' + nibble : 'A' + (nibble - 10));
    }
    *out++ = '\n';
    *out = '\0';
    append_proxy_line(buf);
}

static int replace_file_name(WCHAR *path, const WCHAR *name) {
    WCHAR *slash = NULL;
    size_t name_len = 0;

    for (WCHAR *p = path; *p != L'\0'; ++p) {
        if (*p == L'\\' || *p == L'/') {
            slash = p;
        }
    }
    if (slash == NULL) {
        return 0;
    }
    while (name[name_len] != L'\0') {
        name_len++;
    }
    if ((size_t)(slash - path) + 1 + name_len + 1 > MAX_PATH) {
        return 0;
    }
    lstrcpyW(slash + 1, name);
    return 1;
}

static int file_is_present(const WCHAR *path) {
    DWORD attr = GetFileAttributesW(path);
    return attr != INVALID_FILE_ATTRIBUTES && (attr & FILE_ATTRIBUTE_DIRECTORY) == 0;
}

static DWORD WINAPI host_thread(LPVOID unused) {
    HMODULE hostfxr;
    hostfxr_initialize_for_runtime_config_fn init;
    hostfxr_get_runtime_delegate_fn get_delegate;
    hostfxr_close_fn close_context;
    load_assembly_and_get_function_pointer_fn load_assembly;
    startup_hook_fn hook;
    void *context;
    WCHAR config[MAX_PATH];
    WCHAR plugin[MAX_PATH];
    DWORD n;
    int32_t rc;
    int i;

    (void)unused;
    for (i = 0; i < 600; ++i) {
        if (GetModuleHandleW(L"coreclr.dll") != NULL && GetModuleHandleW(L"hostfxr.dll") != NULL) {
            break;
        }
        Sleep(100);
    }
    if (GetModuleHandleW(L"coreclr.dll") == NULL || GetModuleHandleW(L"hostfxr.dll") == NULL) {
        append_proxy_line("host_load failed: .NET host did not appear\n");
        return 0;
    }

    /* Godot has loaded the runtime. Give its own initialize a moment to finish
       before asking that same host for a delegate. */
    Sleep(500);
    hostfxr = GetModuleHandleW(L"hostfxr.dll");
    init = (hostfxr_initialize_for_runtime_config_fn)GetProcAddress(
        hostfxr, "hostfxr_initialize_for_runtime_config");
    get_delegate = (hostfxr_get_runtime_delegate_fn)GetProcAddress(
        hostfxr, "hostfxr_get_runtime_delegate");
    close_context = (hostfxr_close_fn)GetProcAddress(hostfxr, "hostfxr_close");
    if (init == NULL || get_delegate == NULL) {
        append_proxy_line("host_load failed: hostfxr exports missing\n");
        return 0;
    }

    n = GetModuleFileNameW(hostfxr, config, MAX_PATH);
    if (n == 0 || n >= MAX_PATH ||
        !replace_file_name(config, L"GamesByMalcs.Melvor2.runtimeconfig.json") ||
        !file_is_present(config)) {
        append_proxy_line("host_load failed: runtimeconfig missing\n");
        return 0;
    }

    n = GetModuleFileNameW(g_self, plugin, MAX_PATH);
    if (n == 0 || n >= MAX_PATH ||
        !replace_file_name(plugin, L"queue-plugin\\MelvorQueue.dll") ||
        !file_is_present(plugin)) {
        append_proxy_line("host_load failed: MelvorQueue.dll missing\n");
        return 0;
    }

    context = NULL;
    rc = init(config, NULL, &context);
    append_labeled_code("host_load initialize", rc);
    if (!((rc == 0 || rc == 1 || rc == 2) && context != NULL)) {
        append_proxy_line("host_load failed: self-contained runtime, hostfxr returned no context\n");
        return 0;
    }

    load_assembly = NULL;
    rc = get_delegate(context, HDT_LOAD_ASSEMBLY_AND_GET_FUNCTION_POINTER, (void **)&load_assembly);
    if (rc != 0 || load_assembly == NULL) {
        append_labeled_code("host_load failed: get_runtime_delegate", rc);
        if (close_context != NULL) {
            close_context(context);
        }
        return 0;
    }

    hook = NULL;
    rc = load_assembly(plugin, L"StartupHook, MelvorQueue", L"Initialize",
                       L"System.Action, System.Private.CoreLib", NULL, (void **)&hook);
    if (rc != 0 || hook == NULL) {
        append_labeled_code("host_load failed: load StartupHook.Initialize", rc);
        if (close_context != NULL) {
            close_context(context);
        }
        return 0;
    }

    hook();
    if (close_context != NULL) {
        close_context(context);
    }
    append_proxy_line("host_load called StartupHook.Initialize\n");
    return 0;
}

static void note_first_forward(void) {
    WCHAR path[MAX_PATH];
    WCHAR hook[MAX_PATH];
    WCHAR *slash;
    DWORD n;
    DWORD attr;
    DWORD wrote;
    int exists;
    int used;
    char utf8[MAX_PATH * 3];
    char line[MAX_PATH * 3 + 80];
    char *src;
    HANDLE file;
    const char *prefix = "first_forward DOTNET_STARTUP_HOOKS=[";
    const char *mid_yes = "] file_exists=yes\n";
    const char *mid_no = "] file_exists=no\n";
    const char *tail;

    HANDLE thread;

    if (InterlockedCompareExchange(&g_logged, 1, 0) != 0) {
        return;
    }

    thread = CreateThread(NULL, 0, host_thread, NULL, 0, NULL);
    if (thread != NULL) {
        CloseHandle(thread);
    }

    n = GetModuleFileNameW(g_self, path, MAX_PATH);
    if (n == 0 || n >= MAX_PATH) {
        return;
    }

    slash = NULL;
    for (WCHAR *p = path; *p != L'\0'; ++p) {
        if (*p == L'\\' || *p == L'/') {
            slash = p;
        }
    }
    if (slash == NULL) {
        return;
    }
    if ((size_t)(slash - path) + 10 >= MAX_PATH) {
        return;
    }
    lstrcpyW(slash + 1, L"proxy.log");

    hook[0] = L'\0';
    exists = 0;
    n = GetEnvironmentVariableW(L"DOTNET_STARTUP_HOOKS", hook, MAX_PATH);
    if (n == 0 || n >= MAX_PATH) {
        hook[0] = L'\0';
    } else {
        attr = GetFileAttributesW(hook);
        if (attr != INVALID_FILE_ATTRIBUTES && (attr & FILE_ATTRIBUTE_DIRECTORY) == 0) {
            exists = 1;
        }
    }

    if (WideCharToMultiByte(CP_UTF8, 0, hook, -1, utf8, (int)sizeof(utf8), NULL, NULL) <= 0) {
        utf8[0] = '\0';
    }
    for (src = utf8; *src != '\0'; ++src) {
        if (*src == '\n' || *src == '\r') {
            *src = ' ';
        }
    }

    used = 0;
    for (src = (char *)prefix; *src != '\0' && used + 1 < (int)sizeof(line); ++src) {
        line[used++] = *src;
    }
    for (src = utf8; *src != '\0' && used + 1 < (int)sizeof(line); ++src) {
        line[used++] = *src;
    }
    tail = exists ? mid_yes : mid_no;
    for (src = (char *)tail; *src != '\0' && used + 1 < (int)sizeof(line); ++src) {
        line[used++] = *src;
    }
    line[used] = '\0';

    file = CreateFileW(path, FILE_APPEND_DATA, FILE_SHARE_READ | FILE_SHARE_WRITE,
                       NULL, OPEN_ALWAYS, FILE_ATTRIBUTE_NORMAL, NULL);
    if (file == INVALID_HANDLE_VALUE) {
        return;
    }
    WriteFile(file, line, (DWORD)used, &wrote, NULL);
    CloseHandle(file);
}

static HMODULE system_winmm(void) {
    HMODULE loaded;
    HMODULE prev;

    if (g_real != NULL) {
        return g_real;
    }

    loaded = LoadLibraryW(L"C:\\Windows\\System32\\winmm.dll");
    if (loaded == NULL || loaded == g_self) {
        return NULL;
    }

    prev = InterlockedCompareExchangePointer((PVOID *)&g_real, loaded, NULL);
    if (prev != NULL) {
        FreeLibrary(loaded);
        return prev;
    }
    return loaded;
}

FARPROC prepare_and_get(int index) {
    HMODULE mod;
    FARPROC fn;
    HMODULE owner;

    note_first_forward();
    if (index < 0 || index >= WINMM_EXPORT_COUNT) {
        return NULL;
    }

    fn = g_slots[index];
    if (fn != NULL) {
        return fn;
    }

    mod = system_winmm();
    if (mod == NULL) {
        return NULL;
    }

    fn = GetProcAddress(mod, k_export_names[index]);
    if (fn == NULL) {
        return NULL;
    }

    owner = NULL;
    if (GetModuleHandleExW(GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS |
                           GET_MODULE_HANDLE_EX_FLAG_UNCHANGED_REFCOUNT,
                           (LPCWSTR)fn, &owner) && owner == g_self) {
        return NULL;
    }

    g_slots[index] = fn;
    return fn;
}

static void set_startup_hook(HINSTANCE self) {
    WCHAR path[MAX_PATH];
    DWORD n;
    WCHAR *slash;
    const WCHAR suffix[] = L"\\queue-plugin\\MelvorQueue.dll";
    size_t dir_len;
    size_t suffix_len;
    DWORD attr;

    n = GetModuleFileNameW(self, path, MAX_PATH);
    if (n == 0 || n >= MAX_PATH) {
        return;
    }

    slash = NULL;
    for (WCHAR *p = path; *p != L'\0'; ++p) {
        if (*p == L'\\' || *p == L'/') {
            slash = p;
        }
    }
    if (slash == NULL) {
        return;
    }

    dir_len = (size_t)(slash - path);
    suffix_len = (sizeof(suffix) / sizeof(WCHAR)) - 1;
    if (dir_len + suffix_len + 1 > MAX_PATH) {
        return;
    }

    lstrcpyW(slash, suffix);
    attr = GetFileAttributesW(path);
    if (attr == INVALID_FILE_ATTRIBUTES || (attr & FILE_ATTRIBUTE_DIRECTORY)) {
        return;
    }

    SetEnvironmentVariableW(L"DOTNET_STARTUP_HOOKS", path);
}

BOOL WINAPI DllMain(HINSTANCE self, DWORD reason, LPVOID reserved) {
    (void)reserved;
    if (reason == DLL_PROCESS_ATTACH) {
        g_self = self;
        DisableThreadLibraryCalls(self);
        set_startup_hook(self);
    }
    return TRUE;
}
