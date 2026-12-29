"""Install Play Games in an isolated Android application module. Use a fresh export."""
import argparse, json, re
from pathlib import Path

ROOT = Path(__file__).resolve().parent
import shutil

def install(module, config):
    cfg = json.loads(config.read_text("utf8"))
    package = cfg["package"]
    ids = [cfg["board"], *cfg["achievements"]]
    if not (len(ids) == len(set(ids)) == 4 and all(re.fullmatch(r"[A-Za-z0-9_-]{8,}", i) for i in ids)
            and re.fullmatch(r"[0-9]{5,24}", cfg["number"])
            and re.fullmatch(r"[A-Za-z][A-Za-z0-9_]*(?:\.[A-Za-z][A-Za-z0-9_]*)+", package)):
        raise ValueError("Supply your Android package, Play Games project number and four distinct resource IDs")
    cfg["thresholds"] = [1, 10, 30]
    test = False
    gradle = module/'build.gradle'
    base = module/'src/main' if (module/'src/main/AndroidManifest.xml').exists() else module
    manifest = base/'AndroidManifest.xml'
    xml = manifest.read_text('utf8')
    build = gradle.read_text('utf8')
    if 'android.permission.INTERNET' not in xml:
        xml = xml.replace('</manifest>', '<uses-permission android:name="android.permission.INTERNET" />\n</manifest>')
    if 'com.google.android.gms.games.APP_ID' in xml and '<!-- mars-pgs -->' not in xml:
        raise ValueError('Existing PGS manifest needs manual reconciliation')
    if '<!-- mars-pgs -->' not in xml:
        if 'xmlns:tools=' not in xml:
            xml = xml.replace('<manifest', '<manifest xmlns:tools="http://schemas.android.com/tools"', 1)
        assert '</application>' in xml
        xml = xml.replace('</application>', '''<!-- mars-pgs -->
        <meta-data android:name="com.google.android.gms.games.APP_ID" android:value="@string/mars_games_id" />
        <provider android:name="com.google.android.gms.games.provider.PlayGamesInitProvider"
            android:authorities="${applicationId}.playgamesinitprovider" tools:node="remove" />
    </application>''')
    if '// mars-pgs' not in build:
        build += """
// mars-pgs
android.sourceSets.main.java.srcDir('mars-pgs/java')
android.sourceSets.main.res.srcDir('mars-pgs/res')
dependencies {
    implementation 'com.google.android.gms:play-services-games-v2:22.1.0'
}
"""
    dest = module/'mars-pgs'
    java = dest/'java/tw/mars/pgs'
    values = dest/'res/values'
    for path in (java, values):
        path.mkdir(exist_ok=True, parents=True)
    (values/'mars_games.xml').write_text(f'<resources><string name="mars_games_id" translatable="false">{cfg["number"]}</string></resources>', 'utf8')
    config = f"""package tw.mars.pgs;
final class GameConfig {{
    static final boolean LIVE = {str(not test).lower()};
    static final String PACKAGE = "{package}";
    static final String BOARD = "{cfg['board']}";
    static final String[] AWARDS = {{{', '.join(map(json.dumps,cfg['achievements']))}}};
    static final long[] LEVELS = {{{', '.join(map(str,cfg['thresholds']))}}};
}}
"""
    (java/'GameConfig.java').write_text(config,'utf8')
    (java/'PlayHost.java').write_bytes((ROOT/'PlayHost.java').read_bytes())
    manifest.write_text(xml,'utf8')
    gradle.write_text(build,'utf8')

    shutil.copyfile(ROOT/'MarsPlayPlugin.java', java/'MarsPlayPlugin.java')
    if 'org.godotengine.plugin.v2.MarsPlayPlugin' not in xml:
        meta = '<meta-data android:name="org.godotengine.plugin.v2.MarsPlayPlugin" android:value="tw.mars.pgs.MarsPlayPlugin" />'
        manifest.write_text(xml.replace('</application>', meta+'\n</application>'), "utf8")

if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("module", type=Path)
    cli.add_argument("config", type=Path)
    install(**vars(cli.parse_args()))
