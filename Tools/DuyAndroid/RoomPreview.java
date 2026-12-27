package vn.slicevr.tracking;

import android.graphics.Bitmap;
import android.graphics.Canvas;
import android.graphics.Paint;
import android.graphics.Path;
import android.media.Image;
import com.google.ar.core.Camera;
import com.google.ar.core.CameraIntrinsics;
import com.google.ar.core.Plane;
import com.google.ar.core.Pose;
import com.google.ar.core.Session;
import com.google.ar.core.TrackingState;
import java.nio.ByteBuffer;
import java.nio.FloatBuffer;

/** Pixel 4 XL rear camera in LandscapeLeft. Project contours in CPU image coordinates. */
final class RoomPreview {
    final ByteBuffer pixels;
    final int width;
    private final int height, step;
    private final int[] rgb;
    private final Bitmap bitmap;
    private final Canvas canvas;
    private final Paint paint = new Paint(Paint.ANTI_ALIAS_FLAG);
    private final Path path = new Path();
    private final float[] matrix = new float[16], focal = new float[2], center = new float[2];

    RoomPreview(Image image) {
        step = Math.max(1, (image.getWidth() + 639) / 640);
        width = image.getWidth() / step;
        height = image.getHeight() / step;
        rgb = new int[width * height];
        bitmap = Bitmap.createBitmap(width, height, Bitmap.Config.ARGB_8888);
        canvas = new Canvas(bitmap);
        pixels = ByteBuffer.allocateDirect(bitmap.getByteCount());
        paint.setStrokeWidth(2.5f);
    }

    int draw(Image image, Camera camera, Session session) {
        convert(image.getPlanes());
        bitmap.setPixels(rgb, 0, width, 0, 0, width, height);
        int visible = 0;
        if (camera.getTrackingState() == TrackingState.TRACKING) {
            CameraIntrinsics lens = camera.getImageIntrinsics();
            lens.getFocalLength(focal, 0);
            lens.getPrincipalPoint(center, 0);
            Pose view = camera.getPose().inverse();
            for (Plane plane : session.getAllTrackables(Plane.class)) {
                if (plane.getTrackingState() != TrackingState.TRACKING || plane.getSubsumedBy() != null)
                    continue;
                view.compose(plane.getCenterPose()).toMatrix(matrix, 0);
                if (outline(plane.getPolygon())) visible++;
            }
        }
        pixels.rewind();
        bitmap.copyPixelsToBuffer(pixels);
        pixels.rewind();
        return visible;
    }

    // Plane vertices are (x,0,z). Clip edges against the camera near plane before projection.
    private boolean outline(FloatBuffer polygon) {
        int n = polygon.limit();
        if (n < 6) return false;
        final float near = .05f;
        float px = 0, py = 0, pd = 0;
        path.rewind();
        started = false;
        for (int i = -2; i < n; i += 2) {
            int j = i < 0 ? n - 2 : i;
            float u = polygon.get(j), v = polygon.get(j + 1);
            float x = matrix[0] * u + matrix[8] * v + matrix[12];
            float y = matrix[1] * u + matrix[9] * v + matrix[13];
            float d = -(matrix[2] * u + matrix[10] * v + matrix[14]);
            if (i >= 0) {
                if ((d >= near) != (pd >= near)) {
                    float t = (near - pd) / (d - pd);
                    vertex(px + t * (x - px), py + t * (y - py), near);
                }
                if (d >= near) vertex(x, y, d);
            }
            px = x;
            py = y;
            pd = d;
        }
        if (path.isEmpty()) return false;
        path.close();
        int save = canvas.save();
        boolean visible = canvas.clipPath(path);
        if (visible) canvas.drawColor(0x4700edab);
        canvas.restoreToCount(save);
        if (visible) {
            paint.setStyle(Paint.Style.STROKE);
            paint.setColor(0xff43ffd1);
            canvas.drawPath(path, paint);
        }
        return visible;
    }

    private boolean started;
    private void vertex(float x, float y, float depth) {
        float u = (center[0] + focal[0] * x / depth) / step;
        float v = (center[1] - focal[1] * y / depth) / step;
        if (started) path.lineTo(u, v);
        else path.moveTo(u, v);
        started = true;
    }

    private static int channel(int value) {
        return Math.min(255, Math.max(0, (value + 128) >> 8));
    }

    // Android YUV_420_888 can use separate or interleaved chroma and padded rows.
    private void convert(Image.Plane[] planes) {
        ByteBuffer y = planes[0].getBuffer(), u = planes[1].getBuffer(), v = planes[2].getBuffer();
        int sy = planes[0].getRowStride(), sc = planes[1].getRowStride();
        int stride = planes[1].getPixelStride();
        int k = 0;
        for (int row = 0; row < height; ++row) {
            int luma = row * step * sy;
            int chroma = (row * step / 2) * sc;
            for (int col = 0; col < width; ++col) {
                int at = chroma + (col * step / 2) * stride;
                int c = 298 * ((y.get(luma + col * step) & 255) - 16);
                int d = (u.get(at) & 255) - 128;
                int e = (v.get(at) & 255) - 128;
                rgb[k++] = 0xff000000 | (channel(c + 409 * e) << 16)
                        | (channel(c - 100 * d - 208 * e) << 8) | channel(c + 516 * d);
            }
        }
    }
}
