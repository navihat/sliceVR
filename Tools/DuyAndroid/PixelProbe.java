package vn.slicevr.measure;

import android.app.Activity;
import android.content.Context;
import android.content.Intent;
import android.content.IntentFilter;
import android.hardware.Sensor;
import android.hardware.SensorEvent;
import android.hardware.SensorEventListener;
import android.hardware.SensorManager;
import android.os.BatteryManager;
import android.os.Build;
import android.os.Handler;
import android.os.HandlerThread;
import android.os.PowerManager;
import android.os.SystemClock;
import android.view.Display;
import android.view.Window;
import android.view.WindowManager;
import java.io.BufferedWriter;
import java.io.FileWriter;
import java.io.IOException;
import java.util.concurrent.CountDownLatch;
import java.util.concurrent.TimeUnit;

/** Only the P0 build includes this bridge. No listeners during ordinary gameplay. */
public final class PixelProbe implements SensorEventListener {
    private static final int[] TYPES = {
        Sensor.TYPE_ROTATION_VECTOR, Sensor.TYPE_GAME_ROTATION_VECTOR,
        Sensor.TYPE_GYROSCOPE_UNCALIBRATED
    };

    private final SensorManager manager;
    private final HandlerThread thread = new HandlerThread("SliceVR-IMU");
    private final Handler handler;
    private final BufferedWriter writer;
    private final StringBuilder row = new StringBuilder(192);
    private volatile boolean failed;
    private String available = "";

    public static long now() { return SystemClock.elapsedRealtimeNanos(); }

    private static Display display(Activity activity) {
        return activity.getWindowManager().getDefaultDisplay();
    }

    public static float refresh(Activity activity) { return display(activity).getRefreshRate(); }

    // App window only. Never change global Android display settings or resolution.
    public static void requestMode(Activity activity, int hz) {
        activity.runOnUiThread(() -> {
            if (activity.isFinishing() || activity.isDestroyed()) return;
            Display d = display(activity);
            Display.Mode current = d.getMode();
            for (Display.Mode mode : d.getSupportedModes()) {
                if (current.getPhysicalWidth() != mode.getPhysicalWidth()
                        || current.getPhysicalHeight() != mode.getPhysicalHeight()
                        || Math.abs(hz - mode.getRefreshRate()) > 0.8f) continue;
                Window window = activity.getWindow();
                WindowManager.LayoutParams params = window.getAttributes();
                params.preferredDisplayModeId = mode.getModeId();
                params.preferredRefreshRate = mode.getRefreshRate();
                window.setAttributes(params);
                break;
            }
        });
    }

    public static String environment(Activity activity) {
        Intent b = activity.registerReceiver(null, new IntentFilter(Intent.ACTION_BATTERY_CHANGED));
        PowerManager pm = (PowerManager) activity.getSystemService(Context.POWER_SERVICE);
        int status = Build.VERSION.SDK_INT >= 29 ? pm.getCurrentThermalStatus() : -1;
        int level = b == null ? -1 : b.getIntExtra(BatteryManager.EXTRA_LEVEL, -1);
        int scale = b == null ? -1 : b.getIntExtra(BatteryManager.EXTRA_SCALE, -1);
        int temp = b == null ? -1 : b.getIntExtra(BatteryManager.EXTRA_TEMPERATURE, -1);
        int plugged = b == null ? -1 : b.getIntExtra(BatteryManager.EXTRA_PLUGGED, -1);
        return "battery=" + level + "/" + scale + " temp_deciC=" + temp
            + " thermal=" + status + " power_mask=" + plugged + " usb_power="
            + (plugged < 0 ? "unknown" : (plugged & BatteryManager.BATTERY_PLUGGED_USB) != 0 ? "yes" : "no")
            + " refresh_hz=" + refresh(activity);
    }

    public PixelProbe(Activity activity, String path) throws IOException {
        manager = (SensorManager) activity.getSystemService(Context.SENSOR_SERVICE);
        writer = new BufferedWriter(new FileWriter(path), 65536);
        writer.write("timestamp_ns,type,accuracy,v0,v1,v2,v3,v4,v5\n");
        thread.start();
        handler = new Handler(thread.getLooper());
        for (int type : TYPES) {
            Sensor sensor = manager.getDefaultSensor(type);
            boolean ok = false;
            try {
                ok = sensor != null && manager.registerListener(this, sensor, 10000, handler);
            } catch (RuntimeException ignored) {
                // Record missing streams explicitly, without replacing the Unity input source.
            }
            available += type + "=" + (ok ? sensor.getName() : "unavailable") + " ";
        }
    }

    public String sources() { return available.trim(); }

    @Override public void onSensorChanged(SensorEvent e) {
        if (failed) return;
        row.setLength(0);
        row.append(e.timestamp).append(',').append(e.sensor.getType()).append(',').append(e.accuracy);
        for (int i = 0; i < 6; i++) {
            row.append(',');
            if (i < e.values.length) row.append(e.values[i]);
        }
        try {
            writer.append(row).append('\n');
        } catch (IOException ex) {
            failed = true;
        }
    }

    @Override public void onAccuracyChanged(Sensor sensor, int accuracy) {}

    public boolean finish() throws InterruptedException {
        manager.unregisterListener(this);
        CountDownLatch done = new CountDownLatch(1);
        handler.post(() -> {
            try { writer.close(); } catch (IOException ex) { failed = true; }
            finally { done.countDown(); }
        });
        thread.quitSafely();
        return done.await(1500, TimeUnit.MILLISECONDS) && !failed;
    }
}
