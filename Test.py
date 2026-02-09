import socket
import struct
import os
import random
import time

def ensure_dir(directory):
    if not os.path.exists(directory):
        os.makedirs(directory)

def run_agent(ip="127.0.0.1", port=5005):
    ensure_dir("temp_frame")
    
    try:
        sock = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
        sock.connect((ip, port))
        print(f"Connected to {ip}:{port}")
        
        frame_idx = 0
        
        # Screen resolution (Hardcoded for request, but can be dynamic)
        # Unity default often determines this, assuming 1920x1080 or based on received frame
        # For clicking, we need somewhat valid coordinates. 
        # Standard Full HD
        width = 1920
        height = 1080
        
        corners = [
            (width * 0.8, height * 0.8), # Top-Right (Unity Y is up? No, Input.mousePosition is bottom-left 0,0)
            (width * 0.2, height * 0.8), # Top-Left
            (width * 0.8, height * 0.2), # Bottom-Right
            (width * 0.2, height * 0.2)  # Bottom-Left
        ]

        while True:
            # 1. Receive Frame Length (4 bytes)
            data = sock.recv(4)
            if not data: break
            length = struct.unpack('<I', data)[0]
            
            # 2. Receive Frame Data
            frame_data = b''
            while len(frame_data) < length:
                chunk = sock.recv(min(length - len(frame_data), 4096))
                if not chunk: break
                frame_data += chunk
                
            # 3. Save Frame to temp_frame
            with open(f"temp_frame/frame_{frame_idx}.jpg", "wb") as f:
                f.write(frame_data)
            
            print(f"Saved frame {frame_idx}, size: {length} bytes")
            frame_idx += 1
            
            # 4. Send Random Action (Move Command)
            # Pick a random corner
            target = random.choice(corners)
            
            # Protocol: [Command: 1 byte ('M')] [X: 4 bytes float] [Y: 4 bytes float]
            cmd = b'M'
            payload = struct.pack('<ff', target[0], target[1])
            sock.sendall(cmd + payload)
            print(f"Sent Move to {target}")

    except Exception as e:
        print(f"Error: {e}")
    finally:
        sock.close()

if __name__ == "__main__":
    run_agent()
