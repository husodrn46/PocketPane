"""Local multicast smoke test. No packet or device identifiers are logged."""
import socket
import time
import sys

interface = socket.inet_aton(sys.argv[1] if len(sys.argv) > 1 else '0.0.0.0')

group = "224.0.0.251"
with socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as s:
    s.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
    s.bind(("", 5353))
    s.setsockopt(socket.IPPROTO_IP, socket.IP_ADD_MEMBERSHIP,
                 socket.inet_aton(group) + interface)
    s.setsockopt(socket.IPPROTO_IP, socket.IP_MULTICAST_IF, interface)
    s.settimeout(.5)
    services = {b"_airplay", b"_raop"}
    for _ in range(3):
        for service in services:
            question = bytes([len(service)]) + service + b"\x04_tcp\x05local\0\0\x0c\0\x01"
            s.sendto(b"\0\0\0\0\0\x01" + bytes(6) + question, (group, 5353))
        until = time.monotonic() + 1
        while services and time.monotonic() < until:
            try:
                packet = s.recv(9000)
            except socket.timeout:
                continue
            if len(packet) >= 12 and packet[2] & 128 and b"PocketPane" in packet:
                services = {name for name in services if name not in packet}
        if not services:
            break
    if services:
        raise SystemExit(f"No PocketPane answer for {services}")
    print("PocketPane advertised both AirPlay and RAOP locally.")
