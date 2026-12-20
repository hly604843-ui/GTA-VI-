"""Windows entry point. Builds and launches the same WPF app as the BAT file."""
from pathlib import Path
import subprocess
import sys
base = Path(__file__).resolve().parent
if sys.platform != 'win32':
    raise SystemExit('This tool requires Windows.')
subprocess.run(['cmd.exe', '/c', 'call', str(base / 'build exe for window.bat'), '/run'], cwd=base, check=True)
