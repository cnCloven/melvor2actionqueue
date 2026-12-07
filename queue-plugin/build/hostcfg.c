#include <windows.h>
#include <stdint.h>
#include <stdio.h>

typedef int32_t (__cdecl *init_fn)(const wchar_t *, const void *, void **);
typedef int32_t (__cdecl *init_cmd_fn)(int, const wchar_t **, const void *, void **);
typedef void (__cdecl *writer_fn)(const wchar_t *);
typedef writer_fn (__cdecl *set_writer_fn)(writer_fn);

struct params {
    size_t size;
    const wchar_t *host_path;
    const wchar_t *dotnet_root;
};

static void __cdecl on_error(const wchar_t *message) {
    wprintf(L"ERR %ls\n", message);
}

int main(void) {
    HMODULE mod;
    init_fn init;
    set_writer_fn set_writer;
    void *context = NULL;
    struct params p;
    int32_t rc;
    const wchar_t *config =
        L"C:\\SteamLibrary\\steamapps\\common\\Melvor Idle 2\\data_GamesByMalcs.Melvor2_windows_x86_64\\GamesByMalcs.Melvor2.runtimeconfig.json";
    const wchar_t *root =
        L"C:\\SteamLibrary\\steamapps\\common\\Melvor Idle 2\\data_GamesByMalcs.Melvor2_windows_x86_64";
    const wchar_t *host =
        L"C:\\SteamLibrary\\steamapps\\common\\Melvor Idle 2\\data_GamesByMalcs.Melvor2_windows_x86_64\\GamesByMalcs.Melvor2.dll";

    mod = LoadLibraryW(L"C:\\SteamLibrary\\steamapps\\common\\Melvor Idle 2\\data_GamesByMalcs.Melvor2_windows_x86_64\\hostfxr.dll");
    printf("mod %p err %lu\n", mod, GetLastError());
    if (mod == NULL) {
        return 1;
    }
    init_cmd_fn init_cmd;
    const wchar_t *argv[1];

    init = (init_fn)GetProcAddress(mod, "hostfxr_initialize_for_runtime_config");
    init_cmd = (init_cmd_fn)GetProcAddress(mod, "hostfxr_initialize_for_dotnet_command_line");
    set_writer = (set_writer_fn)GetProcAddress(mod, "hostfxr_set_error_writer");
    printf("init %p writer %p\n", init, set_writer);
    if (set_writer != NULL) {
        set_writer(on_error);
    }

    rc = init(config, NULL, &context);
    printf("null params rc 0x%08X handle %p\n", (unsigned)rc, context);

    p.size = sizeof(p);
    p.host_path = host;
    p.dotnet_root = root;
    context = NULL;
    rc = init(config, &p, &context);
    printf("with root rc 0x%08X handle %p\n", (unsigned)rc, context);

    argv[0] = host;
    context = NULL;
    rc = init_cmd(1, argv, &p, &context);
    printf("command line rc 0x%08X handle %p\n", (unsigned)rc, context);
    if (context != NULL) {
        void *again = NULL;
        int32_t rc2 = init_cmd(1, argv, &p, &again);
        printf("command line again rc 0x%08X handle %p\n", (unsigned)rc2, again);
    }
    return 0;
}
