package com.jucod.pyramidon;

import android.app.Activity;
import android.os.Build;
import android.os.Bundle;
import android.os.SystemClock;
import android.util.Log;
import android.view.View;
import android.view.WindowInsets;
import android.view.WindowInsetsController;
import android.view.WindowManager;
import android.webkit.ConsoleMessage;
import android.webkit.RenderProcessGoneDetail;
import android.webkit.WebChromeClient;
import android.webkit.WebResourceRequest;
import android.webkit.WebResourceResponse;
import android.webkit.WebSettings;
import android.webkit.WebView;
import android.webkit.WebViewClient;
import android.widget.Toast;

import java.io.ByteArrayInputStream;
import java.io.IOException;
import java.io.InputStream;
import java.util.HashMap;
import java.util.Map;

/**
 * Affiche la version téléphone de Pyramidon, rangée dans l'application, en plein écran.
 * L'application n'a pas l'autorisation d'aller sur Internet : tout vient de ses propres fichiers.
 */
public class Jeu extends Activity {
    /** Adresse réservée par Android pour les fichiers d'une application : elle n'existe pas sur Internet. */
    private static final String HOTE = "appassets.androidplatform.net";

    private WebView page;
    private long dernierRetour = -10000;

    @Override
    protected void onCreate(Bundle etat) {
        super.onCreate(etat);
        getWindow().addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON);

        page = new WebView(this);
        page.setBackgroundColor(0xFF1B1220);
        page.setOverScrollMode(View.OVER_SCROLL_NEVER);
        page.setVerticalScrollBarEnabled(false);
        page.setHorizontalScrollBarEnabled(false);
        page.setHapticFeedbackEnabled(false);
        page.setOnLongClickListener(v -> true);      // un doigt qui reste appuyé ne sélectionne rien

        WebSettings reglages = page.getSettings();
        reglages.setJavaScriptEnabled(true);
        reglages.setDomStorageEnabled(true);         // la partie est gardée ici
        reglages.setMediaPlaybackRequiresUserGesture(false);
        reglages.setAllowFileAccess(false);
        reglages.setAllowContentAccess(false);
        reglages.setTextZoom(100);
        reglages.setUserAgentString(reglages.getUserAgentString() + " PyramidonApp");

        page.setWebViewClient(new Fichiers());
        page.setWebChromeClient(new WebChromeClient() {
            @Override
            public boolean onConsoleMessage(ConsoleMessage m) {
                Log.println(m.messageLevel() == ConsoleMessage.MessageLevel.ERROR ? Log.ERROR : Log.INFO, "Pyramidon", m.message());
                return true;
            }
        });
        setContentView(page);
        page.loadUrl("https://" + HOTE + "/index.html");
    }

    /** Donne à la page les fichiers du jeu, et rien d'autre. */
    private class Fichiers extends WebViewClient {
        @Override
        public WebResourceResponse shouldInterceptRequest(WebView vue, WebResourceRequest demande) {
            String chemin = demande.getUrl().getPath();
            if (HOTE.equals(demande.getUrl().getHost()) && chemin != null && chemin.length() > 1) {
                // les fichiers .gz sont rangés déjà décompressés dans l'application
                String nom = chemin.substring(1).replaceFirst("\\.gz$", "");
                try {
                    InputStream flux = getAssets().open("jeu/" + nom);
                    Map<String, String> entetes = new HashMap<>();
                    entetes.put("Cache-Control", "no-store");
                    entetes.put("Content-Length", String.valueOf(flux.available()));
                    return new WebResourceResponse(type(nom), texte(nom) ? "utf-8" : null, 200, "OK", entetes, flux);
                } catch (IOException absent) {
                    Log.i("Pyramidon", "fichier absent : " + nom);
                }
            }
            return new WebResourceResponse("text/plain", "utf-8", 404, "Absent", new HashMap<>(), new ByteArrayInputStream(new byte[0]));
        }

        @Override
        public boolean shouldOverrideUrlLoading(WebView vue, WebResourceRequest demande) {
            return true;                             // on ne quitte jamais le jeu
        }

        @Override
        public boolean onRenderProcessGone(WebView vue, RenderProcessGoneDetail detail) {
            Log.e("Pyramidon", "la page s'est arrêtée, on la relance");
            recreate();
            return true;
        }
    }

    private static boolean texte(String nom) {
        return nom.endsWith(".html") || nom.endsWith(".js");
    }

    private static String type(String nom) {
        if (nom.endsWith(".html")) return "text/html";
        if (nom.endsWith(".js")) return "text/javascript";
        if (nom.endsWith(".wasm")) return "application/wasm";
        return "application/octet-stream";
    }

    @Override
    public void onWindowFocusChanged(boolean devant) {
        super.onWindowFocusChanged(devant);
        if (!devant) return;
        if (Build.VERSION.SDK_INT >= 30) {
            WindowInsetsController barres = getWindow().getInsetsController();
            if (barres == null) return;
            barres.setSystemBarsBehavior(WindowInsetsController.BEHAVIOR_SHOW_TRANSIENT_BARS_BY_SWIPE);
            barres.hide(WindowInsets.Type.systemBars());
        } else {
            getWindow().getDecorView().setSystemUiVisibility(View.SYSTEM_UI_FLAG_IMMERSIVE_STICKY | View.SYSTEM_UI_FLAG_FULLSCREEN
                | View.SYSTEM_UI_FLAG_HIDE_NAVIGATION | View.SYSTEM_UI_FLAG_LAYOUT_STABLE
                | View.SYSTEM_UI_FLAG_LAYOUT_FULLSCREEN | View.SYSTEM_UI_FLAG_LAYOUT_HIDE_NAVIGATION);
        }
    }

    /** Un enfant touche souvent « retour » sans le vouloir : il faut appuyer deux fois pour sortir. */
    @Override
    public void onBackPressed() {
        long maintenant = SystemClock.uptimeMillis();
        if (maintenant - dernierRetour < 2500) moveTaskToBack(true);
        else Toast.makeText(this, "Appuie encore une fois pour quitter", Toast.LENGTH_SHORT).show();
        dernierRetour = maintenant;
    }

    @Override
    protected void onPause() {
        super.onPause();
        page.onPause();
    }

    @Override
    protected void onResume() {
        super.onResume();
        page.onResume();
    }

    @Override
    protected void onDestroy() {
        page.destroy();
        super.onDestroy();
    }
}
