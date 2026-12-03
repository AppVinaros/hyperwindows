"""Lanza un programa en un escritorio de Windows oculto: las ventanas de prueba no se ven ni tocan las del usuario.

python pruebas/oculto.py salida.txt programa.exe argumentos…
"""
import ctypes, os, subprocess, sys
from ctypes import wintypes as w

class SI(ctypes.Structure):
    _fields_ = [("cb", w.DWORD), ("r", w.LPWSTR), ("desktop", w.LPWSTR), ("title", w.LPWSTR)] + [(n, w.DWORD) for n in ("x", "y", "cx", "cy", "cc", "cl", "fill", "flags")]         + [("show", w.WORD), ("cb2", w.WORD), ("r2", ctypes.c_void_p), ("i", w.HANDLE), ("o", w.HANDLE), ("e", w.HANDLE)]
class PI(ctypes.Structure):
    _fields_ = [("p", w.HANDLE), ("t", w.HANDLE), ("pid", w.DWORD), ("tid", w.DWORD)]

u, k = ctypes.WinDLL("user32", use_last_error=True), ctypes.WinDLL("kernel32", use_last_error=True)
u.CreateDesktopW.restype = w.HANDLE
u.CreateDesktopW.argtypes = [w.LPCWSTR, ctypes.c_void_p, ctypes.c_void_p, w.DWORD, w.DWORD, ctypes.c_void_p]
k.WaitForSingleObject.argtypes = [w.HANDLE, w.DWORD]
k.GetExitCodeProcess.argtypes = [w.HANDLE, ctypes.POINTER(w.DWORD)]
k.TerminateProcess.argtypes = [w.HANDLE, w.UINT]
if not u.CreateDesktopW("HyperWindowsPruebas", None, None, 0, 0x10000000, None): raise ctypes.WinError(ctypes.get_last_error())
os.environ["OCULTO"] = "1"  # sin fotos: un escritorio oculto no se pinta
salida = open(sys.argv[1], "wb")
import msvcrt
h = msvcrt.get_osfhandle(salida.fileno())
os.set_handle_inheritable(h, True)
si, pi = SI(), PI()
si.cb, si.desktop, si.flags, si.o, si.e = ctypes.sizeof(SI), "HyperWindowsPruebas", 0x100, h, h
orden = ctypes.create_unicode_buffer(subprocess.list2cmdline(sys.argv[2:]))
if not k.CreateProcessW(None, orden, None, None, True, 0x08000000, None, None, ctypes.byref(si), ctypes.byref(pi)): raise ctypes.WinError(ctypes.get_last_error())
if k.WaitForSingleObject(pi.p, 200000): k.TerminateProcess(pi.p, 99)
c = w.DWORD()
k.GetExitCodeProcess(pi.p, ctypes.byref(c))
sys.exit(c.value)
