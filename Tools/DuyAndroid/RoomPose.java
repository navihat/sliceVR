package vn.slicevr.tracking;

import android.app.Activity;
import android.view.Surface;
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
    private long lastFrame;
    private long lastChange;
    private Frame current;
    private RoomPreview preview;
    private long previewFrame;

    public RoomPose(Activity activity, int width, int height) throws Exception {
        session = new Session(activity.getApplicationContext());
        try {
            Config config = session.getConfig();
            config.setTextureUpdateMode(Config.TextureUpdateMode.EXPOSE_HARDWARE_BUFFER);
            config.setUpdateMode(Config.UpdateMode.LATEST_CAMERA_IMAGE);
            config.setPlaneFindingMode(Config.PlaneFindingMode.HORIZONTAL_AND_VERTICAL);
            config.setLightEstimationMode(Config.LightEstimationMode.DISABLED);
            session.configure(config);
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

    public float[] read() throws Exception {
        Frame frame = session.update();
        current = frame;
        Camera camera = frame.getCamera();
        long timestamp = frame.getTimestamp();
        if (timestamp == 0 || camera.getTrackingState() != TrackingState.TRACKING) return null;
        if (timestamp != lastFrame) {
            lastFrame = timestamp;
            lastChange = System.nanoTime();
        } else if (System.nanoTime() - lastChange > 300000000L) {
            return null;
        }
        Pose view = camera.getDisplayOrientedPose();
        if (anchor == null) {
            anchor = session.createAnchor(Pose.makeTranslation(view.tx(), view.ty(), view.tz()));
        }
        if (anchor.getTrackingState() != TrackingState.TRACKING) return null;
        Pose relative = anchor.getPose().inverse().compose(view);
        relative.getTranslation(sample, 0);
        relative.getRotationQuaternion(sample, 3);
        return sample;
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
