package com.praneeth.vrroom;

import android.content.Context;
import android.graphics.Bitmap;
import android.util.Log;

import com.google.mediapipe.framework.image.BitmapImageBuilder;
import com.google.mediapipe.framework.image.MPImage;
import com.google.mediapipe.tasks.components.containers.Category;
import com.google.mediapipe.tasks.components.containers.Landmark;
import com.google.mediapipe.tasks.components.containers.NormalizedLandmark;
import com.google.mediapipe.tasks.core.BaseOptions;
import com.google.mediapipe.tasks.core.Delegate;
import com.google.mediapipe.tasks.vision.core.RunningMode;
import com.google.mediapipe.tasks.vision.handlandmarker.HandLandmarker;
import com.google.mediapipe.tasks.vision.handlandmarker.HandLandmarkerResult;

import java.io.ByteArrayOutputStream;
import java.io.InputStream;
import java.nio.ByteBuffer;
import java.nio.ByteOrder;
import java.util.List;

/**
 * Runs Google MediaPipe hand tracking for the VR Room Unity app.
 * Unity sends small RGBA camera pictures with submit(); results are picked up with poll().
 */
public final class HandBridge {
    private static final String TAG = "VRRoomHands";
    private static HandLandmarker landmarker;
    private static Bitmap bitmap;
    private static ByteBuffer pixels;
    private static volatile float[] latest;
    private static volatile int inFlight;
    private static long lastTs = -1;

    private static volatile String state = "idle";

    private HandBridge() {}

    /** Starts loading in the background, so the app never freezes. Check progress with state(). */
    public static synchronized void startInit(final Context context, final String modelName) {
        if (!"idle".equals(state)) return;
        state = "loading";
        Thread t = new Thread(() -> {
            String err = init(context, modelName);
            state = err.isEmpty() ? "ready" : err;
        }, "VRRoomHandsInit");
        t.setDaemon(true);
        t.start();
    }

    /** "loading", "ready", or an error message. */
    public static String state() { return state; }

    /** Loads the model from the app's assets (StreamingAssets). Returns "" when ready, otherwise the error. */
    public static synchronized String init(Context context, String modelName) {
        if (landmarker != null) return "";
        try {
            InputStream in = context.getAssets().open(modelName);
            ByteArrayOutputStream out = new ByteArrayOutputStream();
            byte[] chunk = new byte[65536];
            int n;
            while ((n = in.read(chunk)) > 0) out.write(chunk, 0, n);
            in.close();
            byte[] bytes = out.toByteArray();
            ByteBuffer model = ByteBuffer.allocateDirect(bytes.length).order(ByteOrder.nativeOrder());
            model.put(bytes);
            model.rewind();

            // CPU is the safe choice next to ARCore and Unity, which already use the GPU.
            String err = create(context, model, Delegate.CPU);
            return err == null ? "" : err;
        } catch (Exception e) {
            Log.e(TAG, "init failed", e);
            return "model not found (" + e.getMessage() + ")";
        }
    }

    private static String create(Context context, ByteBuffer model, Delegate delegate) {
        try {
            BaseOptions base = BaseOptions.builder().setModelAssetBuffer(model).setDelegate(delegate).build();
            HandLandmarker.HandLandmarkerOptions options = HandLandmarker.HandLandmarkerOptions.builder()
                    .setBaseOptions(base)
                    .setRunningMode(RunningMode.LIVE_STREAM)
                    .setNumHands(2)
                    .setMinHandDetectionConfidence(0.5f)
                    .setMinHandPresenceConfidence(0.5f)
                    .setMinTrackingConfidence(0.5f)
                    .setResultListener(HandBridge::onResult)
                    .setErrorListener(e -> { inFlight = 0; Log.e(TAG, "error", e); })
                    .build();
            landmarker = HandLandmarker.createFromOptions(context, options);
            return null;
        } catch (Throwable t) {
            landmarker = null;
            return String.valueOf(t.getMessage());
        }
    }

    /** Sends one RGBA picture. Returns false if the previous picture is still being processed. */
    public static boolean submit(byte[] rgba, int width, int height, long timestampMs) {
        HandLandmarker lm = landmarker;
        if (lm == null || inFlight > 0 || timestampMs <= lastTs) return false;
        try {
            if (bitmap == null || bitmap.getWidth() != width || bitmap.getHeight() != height) {
                bitmap = Bitmap.createBitmap(width, height, Bitmap.Config.ARGB_8888);
                pixels = ByteBuffer.allocateDirect(width * height * 4);
            }
            pixels.rewind();
            pixels.put(rgba, 0, Math.min(rgba.length, pixels.capacity()));
            pixels.rewind();
            bitmap.copyPixelsFromBuffer(pixels);
            MPImage image = new BitmapImageBuilder(bitmap).build();
            inFlight = 1;
            lastTs = timestampMs;
            lm.detectAsync(image, timestampMs);
            return true;
        } catch (Throwable t) {
            inFlight = 0;
            Log.e(TAG, "submit failed", t);
            return false;
        }
    }

    private static void onResult(HandLandmarkerResult result, MPImage input) {
        List<List<NormalizedLandmark>> img = result.landmarks();
        List<List<Landmark>> world = result.worldLandmarks();
        List<List<Category>> handed = result.handedness();
        int count = Math.min(img.size(), Math.min(world.size(), handed.size()));
        float[] out = new float[2 + count * (2 + 63 + 63)];
        out[0] = result.timestampMs();
        out[1] = count;
        int o = 2;
        for (int h = 0; h < count; h++) {
            Category c = handed.get(h).isEmpty() ? null : handed.get(h).get(0);
            out[o++] = c != null && "Right".equals(c.categoryName()) ? 1f : 0f;
            out[o++] = c != null ? c.score() : 0f;
            for (NormalizedLandmark l : img.get(h)) { out[o++] = l.x(); out[o++] = l.y(); out[o++] = l.z(); }
            for (Landmark l : world.get(h)) { out[o++] = l.x(); out[o++] = l.y(); out[o++] = l.z(); }
        }
        latest = out;
        inFlight = 0;
    }

    /** Returns the newest result once (or an empty array when there is nothing new). */
    public static float[] poll() {
        float[] r = latest;
        latest = null;
        return r != null ? r : new float[0];
    }

    public static synchronized void close() {
        if (landmarker != null) { landmarker.close(); landmarker = null; }
    }
}
