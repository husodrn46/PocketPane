// Local integration fixture only. Never linked into the shipping receiver.
#include <windows.h>
#include <gst/video/videooverlay.h>
static uintptr_t surface;
void video_renderer_set_window_handle(uintptr_t handle) { surface = handle; }
#include "../native/host.hpp"

static GstBusSyncReply prepare(GstBus *, GstMessage *msg, gpointer) {
    if (gst_is_video_overlay_prepare_window_handle_message(msg)) {
        auto sink = GST_ELEMENT(GST_MESSAGE_SRC(msg));
        pane_sink(sink);
        gst_video_overlay_set_window_handle(GST_VIDEO_OVERLAY(sink), surface);
    }
    return GST_BUS_PASS;
}

int main() {
    attachPane();
    gst_init(nullptr, nullptr);
    session = true;
    for (auto caps : {"width=360,height=640", "width=640,height=360"}) {
        auto description = std::string("videotestsrc num-buffers=60 is-live=true ! video/x-raw,") +
            caps + ",framerate=30/1 ! videoconvert ! d3d11videosink force-aspect-ratio=true";
        GError *error = nullptr;
        auto pipeline = gst_parse_launch(description.c_str(), &error);
        if (error) return 3;
        auto bus = gst_element_get_bus(pipeline);
        gst_bus_set_sync_handler(bus, prepare, nullptr, nullptr);
        gst_element_set_state(pipeline, GST_STATE_PLAYING);
        auto msg = gst_bus_timed_pop_filtered(bus, 10 * GST_SECOND,
            (GstMessageType)(GST_MESSAGE_ERROR | GST_MESSAGE_EOS));
        if (!msg || GST_MESSAGE_TYPE(msg) != GST_MESSAGE_EOS) return 4;
        report("eos\n");
        gst_message_unref(msg);
        gst_element_set_state(pipeline, GST_STATE_NULL);
        gst_object_unref(bus);
        gst_object_unref(pipeline);
    }
    return 0;
}
