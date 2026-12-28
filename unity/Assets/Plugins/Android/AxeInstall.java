package io.schizod.axe;

import android.app.Activity;
import android.app.PendingIntent;
import android.content.BroadcastReceiver;
import android.content.Context;
import android.content.Intent;
import android.content.IntentFilter;
import android.content.pm.PackageInstaller;
import android.net.Uri;
import android.os.Build;
import android.provider.Settings;
import android.util.Log;
import java.io.File;
import java.io.FileInputStream;
import java.io.InputStream;
import java.io.OutputStream;

// Puts a downloaded build over this one with Android's own installer. Updater.cs reads "state".
public class AxeInstall {
    static final String MARK = "io.schizod.axe.INSTALL";
    // "", "working", "asking", "done", or "failed: why"
    public static volatile String state = "";
    static BroadcastReceiver ear;

    public static boolean allowed(Activity a) { return Build.VERSION.SDK_INT < 26 || a.getPackageManager().canRequestPackageInstalls(); }

    public static void askToAllow(Activity a) {
        a.startActivity(new Intent(Settings.ACTION_MANAGE_UNKNOWN_APP_SOURCES, Uri.parse("package:" + a.getPackageName())));
    }

    public static void start(final Activity a, final String file) {
        state = "working";
        new Thread(() -> {
            try { put(a, new File(file)); }
            catch (Exception e) { Log.e("Axe", "install", e); state = "failed: " + e.getMessage(); }
        }).start();
    }

    static void put(final Activity a, File file) throws Exception {
        Context app = a.getApplicationContext();
        if (ear == null) {
            ear = new BroadcastReceiver() {
                @Override public void onReceive(Context c, Intent note) {
                    int s = note.getIntExtra(PackageInstaller.EXTRA_STATUS, PackageInstaller.STATUS_FAILURE);
                    if (s == PackageInstaller.STATUS_PENDING_USER_ACTION) {
                        Intent ask = note.getParcelableExtra(Intent.EXTRA_INTENT);
                        state = "asking";
                        try { a.startActivity(ask); } catch (Exception e) { state = "failed: " + e.getMessage(); }
                    } else if (s == PackageInstaller.STATUS_SUCCESS) state = "done";
                    else { state = "failed: " + note.getStringExtra(PackageInstaller.EXTRA_STATUS_MESSAGE); Log.e("Axe", state); }
                }
            };
            if (Build.VERSION.SDK_INT >= 33) app.registerReceiver(ear, new IntentFilter(MARK), Context.RECEIVER_NOT_EXPORTED);
            else app.registerReceiver(ear, new IntentFilter(MARK));
        }
        PackageInstaller tool = app.getPackageManager().getPackageInstaller();
        PackageInstaller.SessionParams how = new PackageInstaller.SessionParams(PackageInstaller.SessionParams.MODE_FULL_INSTALL);
        how.setAppPackageName(app.getPackageName());
        // an app may update itself without asking every time, from Android 12 on
        if (Build.VERSION.SDK_INT >= 31) how.setRequireUserAction(PackageInstaller.SessionParams.USER_ACTION_NOT_REQUIRED);
        int id = tool.createSession(how);
        try (PackageInstaller.Session s = tool.openSession(id)) {
            try (InputStream from = new FileInputStream(file); OutputStream to = s.openWrite("axe", 0, file.length())) {
                byte[] part = new byte[1 << 20];
                for (int n; (n = from.read(part)) > 0; ) to.write(part, 0, n);
                s.fsync(to);
            }
            Intent back = new Intent(MARK).setPackage(app.getPackageName());
            int flags = PendingIntent.FLAG_UPDATE_CURRENT | (Build.VERSION.SDK_INT >= 31 ? PendingIntent.FLAG_MUTABLE : 0);
            s.commit(PendingIntent.getBroadcast(app, id, back, flags).getIntentSender());
        }
    }
}
