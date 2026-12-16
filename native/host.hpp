// PocketPane modifications to UxPlay, GPL-3.0-or-later.
#include <gst/gst.h>
#include <atomic>
#include <cstdio>
#include <string>

static HWND host;
static HANDLE channel;
static GWeakRef displaySink;
static std::atomic<bool> session;

static void report(const char *line) {
    DWORD written;
    if (!WriteFile(channel, line, (DWORD)strlen(line), &written, nullptr))
        ExitProcess(0);
}

extern "C" void pane_sink(GstElement *sink) {
    g_weak_ref_set(&displaySink, G_OBJECT(sink));
}

extern "C" gboolean pane_muted() {
    return GetPropW(host, L"PocketPane.Mute") != nullptr;
}

static DWORD WINAPI windowThread(void *ready) {
    HWND child = CreateWindowExW(0, L"STATIC", L"", WS_CHILD | WS_VISIBLE |
        WS_CLIPCHILDREN | WS_CLIPSIBLINGS | SS_BLACKRECT,
        0, 0, 1, 1, host, nullptr, GetModuleHandle(nullptr), nullptr);
    if (!child) ExitProcess(2);
    video_renderer_set_window_handle((uintptr_t)child);
    SetEvent(ready);
    SetTimer(child, 1, 50, nullptr);
    RECT previous = {};
    guint64 last = 0;
    int width = 0, height = 0;
    MSG msg;
    while (GetMessage(&msg, nullptr, 0, 0) > 0) {
        if (msg.message == WM_TIMER && msg.hwnd == child) {
            RECT bounds;
            if (!GetClientRect(host, &bounds) || !IsWindow(child)) ExitProcess(0);
            if (!EqualRect(&previous, &bounds)) {
                MoveWindow(child, 0, 0, bounds.right, bounds.bottom, TRUE);
                previous = bounds;
            }
            auto sink = g_weak_ref_get(&displaySink);
            if (sink) {
                GstStructure *stats = nullptr;
                g_object_get(sink, "stats", &stats, nullptr);
                guint64 count = 0;
                if (stats) {
                    gst_structure_get_uint64(stats, "rendered", &count);
                    gst_structure_free(stats);
                }
                if (session && count && count != last) {
                    char line[64];
                    auto pad = gst_element_get_static_pad(GST_ELEMENT(sink), "sink");
                    auto caps = pad ? gst_pad_get_current_caps(pad) : nullptr;
                    if (caps && gst_caps_get_size(caps)) {
                        auto format = gst_caps_get_structure(caps, 0);
                        int w, h;
                        if (gst_structure_get_int(format, "width", &w) &&
                            gst_structure_get_int(format, "height", &h) &&
                            (w != width || h != height || !last)) {
                            width = w;
                            height = h;
                            snprintf(line, sizeof line, "size %d %d\n", w, h);
                            report(line);
                        }
                    }
                    if (caps) gst_caps_unref(caps);
                    if (pad) gst_object_unref(pad);
                    snprintf(line, sizeof line, "frames %llu\n", (unsigned long long)count);
                    report(line);
                }
                last = count;
                g_object_unref(sink);
            } else last = 0;
            if (!session) last = 0;
        }
        TranslateMessage(&msg);
        DispatchMessage(&msg);
    }
    return 0;
}

static void attachPane() {
    const char *value = getenv("POCKETPANE_HWND");
    if (!value) ExitProcess(2);
    host = (HWND)(uintptr_t)strtoull(value, nullptr, 10);
    if (!IsWindow(host)) ExitProcess(2);
    SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);
    // Keep upstream logs (including credentials and device names) off the event pipe.
    HANDLE self = GetCurrentProcess();
    if (!DuplicateHandle(self, GetStdHandle(STD_OUTPUT_HANDLE), self, &channel,
                         0, FALSE, DUPLICATE_SAME_ACCESS)) ExitProcess(2);
    freopen("NUL", "w", stdout);
    freopen("NUL", "w", stderr);
    g_weak_ref_init(&displaySink, nullptr);
    HANDLE ready = CreateEvent(nullptr, TRUE, FALSE, nullptr);
    HANDLE thread = CreateThread(nullptr, 0, windowThread, ready, 0, nullptr);
    if (!thread || WaitForSingleObject(ready, 5000) != WAIT_OBJECT_0) ExitProcess(2);
    CloseHandle(thread);
    CloseHandle(ready);
}
