package vn.slicevr.tracking;

import android.app.Activity;
import android.app.KeyguardManager;
import android.hardware.camera2.CameraAccessException;
import android.hardware.camera2.CameraManager;
import android.os.PowerManager;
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
import com.google.ar.core.PointCloud;
import com.google.ar.core.Session;
import com.google.ar.core.TrackingState;
import com.google.ar.core.TrackingFailureReason;
import com.google.ar.core.exceptions.CameraNotAvailableException;
import com.google.ar.core.exceptions.NotYetAvailableException;
import java.nio.ByteBuffer;

/** The preview and pose use the same session and frame, on the Unity thread. */
public final class RoomPose {
    private final Session session;
    private final String cameraId;
    private boolean running;
    private Anchor anchor;
    private final float[] sample = new float[7];
    private final ByteBuffer buffer = ByteBuffer.allocateDirect(28).order(ByteOrder.nativeOrder());
    private String reason = "START";
    private final String configuration;
    private long lastFrame;
    private long pausedFrame;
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

    // Chỉ lấy số điểm gần nhất để cảnh báo. Không giữ dữ liệu điểm hay ảnh.
    public int recentPoints() {
        if (current == null) return -1;
        try (PointCloud cloud = current.acquirePointCloud()) {
            long age = current.getTimestamp() - cloud.getTimestamp();
            return age >= 0 && age <= 500000000L ? cloud.getIds().remaining() : -1;
        } catch (RuntimeException unavailable) {
            // Chỉ báo phụ không được làm gián đoạn định vị.
            return -1;
        }
    }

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
            cameraId = selected.getCameraId();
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
        } catch (Exception failure) {
            session.close();
            throw failure;
        }
    }

    // Android có thể trả focus trước khi mở khóa hoặc trước khi Camera2 có lại thiết bị.
    public boolean resumeIfReady(Activity activity) {
        if (running) return true;
        if (activity.isFinishing() || activity.isDestroyed() || !activity.hasWindowFocus()
                || !activity.getSystemService(PowerManager.class).isInteractive()
                || activity.getSystemService(KeyguardManager.class).isKeyguardLocked()) return false;
        CameraManager cameras = activity.getSystemService(CameraManager.class);
        try {
            boolean present = false;
            for (String id : cameras.getCameraIdList()) {
                if (id.equals(cameraId)) { present = true; break; }
            }
            if (!present) return false;
            cameras.getCameraCharacteristics(cameraId);
        } catch (CameraAccessException | IllegalArgumentException temporarilyMissing) {
            return false;
        }
        try {
            session.resume();
        } catch (CameraNotAvailableException busy) {
            return false;
        }
        running = true;
        lastFrame = previewFrame = 0;
        lastChange = System.nanoTime();
        return true;
    }

    public void pause() {
        pausedFrame = Math.max(pausedFrame, lastFrame);
        current = null;
        if (!running) return;
        running = false;
        session.pause();
    }

    public long read() throws Exception {
        // -2 yêu cầu Unity ngừng đọc và thử mở lại chính phiên này.
        if (!running) return -2;
        Frame frame;
        try {
            frame = session.update();
        } catch (CameraNotAvailableException busy) {
            return -2;
        }
        current = frame;
        Camera camera = frame.getCamera();
        long timestamp = frame.getTimestamp();
        if (camera.getTrackingFailureReason() == TrackingFailureReason.CAMERA_UNAVAILABLE)
            return -2;
        // STOPPED is terminal. Do not wait indefinitely or silently create a different origin.
        if (camera.getTrackingState() == TrackingState.STOPPED ||
                (anchor != null && anchor.getTrackingState() == TrackingState.STOPPED)) {
            reason = "STOPPED";
            return -1;
        }
        if (timestamp <= pausedFrame) {
            current = null;
            reason = "STALE";
            return System.nanoTime() - lastChange > 2000000000L ? -2 : 0;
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
            return System.nanoTime() - lastChange > 2000000000L ? -2 : 0;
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
        try {
            pause();
            preview = null;
            if (anchor != null) anchor.detach();
        } finally {
            session.close();
        }
    }
}
