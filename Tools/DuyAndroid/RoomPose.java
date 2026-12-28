package vn.slicevr.tracking;

import android.app.Activity;
import android.view.Surface;
import com.google.ar.core.ArCoreApk;
import com.google.ar.core.CameraConfig;
import java.nio.ByteOrder;
import java.util.List;
import com.google.ar.core.Anchor;
import com.google.ar.core.Camera;
import com.google.ar.core.Config;
import com.google.ar.core.Frame;
import com.google.ar.core.Pose;
import com.google.ar.core.Session;
import com.google.ar.core.TrackingState;
import com.google.ar.core.exceptions.NotYetAvailableException;
import java.nio.ByteBuffer;

/** The preview and pose use the same session and frame, on the Unity thread. */
public final class RoomPose {
    private final Session session;
    private Anchor anchor;
    private final float[] sample = new float[7];
    private final ByteBuffer buffer = ByteBuffer.allocateDirect(28).order(ByteOrder.nativeOrder());
    private String reason = "START";
    private final String configuration;
    private long lastFrame;
    private long lastChange;
    private Frame current;
    private RoomPreview preview;
    private long previewFrame;

    public static int availability(Activity activity) {
        ArCoreApk.Availability result = ArCoreApk.getInstance().checkAvailability(activity);
        if (result.isTransient()) return 0;
        return result == ArCoreApk.Availability.SUPPORTED_INSTALLED ? 1 : -1;
    }

    public String reason() { return reason; }
    public ByteBuffer poseBuffer() { return buffer; }
    public String configuration() { return configuration; }

    public RoomPose(Activity activity, int width, int height, boolean prefer60) throws Exception {
        session = new Session(activity.getApplicationContext());
        try {
            List<CameraConfig> supported = session.getSupportedCameraConfigs(
                new com.google.ar.core.CameraConfigFilter(session));
            boolean has60 = false;
            for (CameraConfig option : supported) {
                if (option.getFacingDirection() != CameraConfig.FacingDirection.BACK ||
                    option.getFpsRange().getUpper() != 60) continue;
                has60 = true;
                if (prefer60) session.setCameraConfig(option);
                break;
            }
            CameraConfig selected = session.getCameraConfig();
            Config config = session.getConfig();
            config.setTextureUpdateMode(Config.TextureUpdateMode.EXPOSE_HARDWARE_BUFFER);
            config.setUpdateMode(Config.UpdateMode.LATEST_CAMERA_IMAGE);
            config.setPlaneFindingMode(Config.PlaneFindingMode.HORIZONTAL_AND_VERTICAL);
            config.setLightEstimationMode(Config.LightEstimationMode.DISABLED);
            session.configure(config);
            configuration = "camera=" + selected.getCameraId() + " image=" + selected.getImageSize()
                + " texture=" + selected.getTextureSize() + " fps=" + selected.getFpsRange()
                + " focus=" + config.getFocusMode() + " has60=" + has60 + " prefer60=" + prefer60;
            // Duy locks the Pixel to LandscapeLeft (natural display is portrait).
            session.setDisplayGeometry(Surface.ROTATION_90, Math.max(width, height), Math.min(width, height));
            resume();
        } catch (Exception failure) {
            session.close();
            throw failure;
        }
    }

    public void resume() throws Exception {
        session.resume();
        lastFrame = 0;
    }

    public void pause() {
        current = null;
        session.pause();
    }

    public long read() throws Exception {
        Frame frame = session.update();
        current = frame;
        Camera camera = frame.getCamera();
        long timestamp = frame.getTimestamp();
        // STOPPED is terminal. Do not wait indefinitely or silently create a different origin.
        if (camera.getTrackingState() == TrackingState.STOPPED ||
                (anchor != null && anchor.getTrackingState() == TrackingState.STOPPED)) {
            reason = "STOPPED";
            return -1;
        }
        if (timestamp == 0 || camera.getTrackingState() != TrackingState.TRACKING) {
            reason = camera.getTrackingFailureReason().name();
            return 0;
        }
        if (timestamp < lastFrame) {
            reason = "OUT_OF_ORDER";
            return 0;
        }
        if (timestamp != lastFrame) {
            lastFrame = timestamp;
            lastChange = System.nanoTime();
        } else if (System.nanoTime() - lastChange > 300000000L) {
            reason = "STALE";
            return 0;
        }
        Pose view = camera.getDisplayOrientedPose();
        if (anchor == null) {
            anchor = session.createAnchor(Pose.makeTranslation(view.tx(), view.ty(), view.tz()));
        }
        if (anchor.getTrackingState() != TrackingState.TRACKING) {
            reason = "ANCHOR_" + anchor.getTrackingState();
            return 0;
        }
        Pose relative = anchor.getPose().inverse().compose(view);
        relative.getTranslation(sample, 0);
        relative.getRotationQuaternion(sample, 3);
        buffer.rewind();
        for (float value : sample) buffer.putFloat(value);
        reason = "OK";
        return timestamp;
    }

    // Only request CPU images during scanning or relocalization. Never keep an Image between frames.
    public int updatePreview() {
        if (current == null || current.getTimestamp() == previewFrame) return -1;
        try (android.media.Image image = current.acquireCameraImage()) {
            if (preview == null) preview = new RoomPreview(image);
            previewFrame = current.getTimestamp();
            return preview.draw(image, current.getCamera(), session);
        } catch (NotYetAvailableException e) {
            return -1;
        }
    }

    public ByteBuffer pixels() { return preview.pixels; }
    public int previewWidth() { return preview.width; }

    public void close() {
        current = null;
        preview = null;
        if (anchor != null) anchor.detach();
        session.close();
    }
}
