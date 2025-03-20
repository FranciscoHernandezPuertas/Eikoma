import os
import threading
import subprocess
import time
import re
import shutil
from queue import Queue

import tkinter.filedialog as fd
import tkinter.messagebox as mb

import customtkinter as ctk  # pip install customtkinter
from CTkToolTip import CTkToolTip  # pip install CTkToolTip

# -------------------- Apariencia y configuración del tema --------------------
# "Dark", "Light", "System"
ctk.set_appearance_mode("Dark")
# Temas: "blue", "green", "dark-blue"
ctk.set_default_color_theme("dark-blue")
# Ajuste de la escala de los widgets
ctk.set_widget_scaling(1.1)
# Ajuste de la escala de la fuente
ctk.set_window_scaling(1.1)

class VmafPopup(ctk.CTkToplevel):
    def __init__(self, master, file_path, current_vmaf, callback):
        super().__init__(master)
        self.callback = callback
        self.countdown = 30
        self.file_path = file_path
        self.current_vmaf = current_vmaf
        self.next_vmaf = current_vmaf - 1
        self.language = master.language  # Obtener el idioma de la ventana principal

        # Configurar título e icono
        self.title("CRF no encontrado" if self.language == "es" else "CRF not found")
       

        self.geometry("420x380")
        self.grab_set()

        # Mensaje informativo
        self.label_msg = ctk.CTkLabel(
            self,
            text=self.get_message_text(),
            wraplength=380,
            justify="center"
        )
        self.label_msg.pack(pady=(20, 10))

        # Label para el countdown
        self.countdown_label = ctk.CTkLabel(
            self, text=self.get_countdown_text()
        )
        self.countdown_label.pack(pady=10)

        # Frame para botones
        self.buttons_frame = ctk.CTkFrame(self)
        self.buttons_frame.pack(pady=10, fill="x", expand=True)

        self.btn_use = ctk.CTkButton(
            self.buttons_frame,
            text="✅ Usar CRF encontrado" if self.language == "es" else "✅ Use found CRF",
            command=self.use_crf
        )
        self.btn_use.pack(pady=5, fill="x", padx=20)

        self.btn_retry = ctk.CTkButton(
            self.buttons_frame,
            text=(f"🔄 Reintentar con min-vmaf {self.next_vmaf}" if self.language == "es" 
                  else f"🔄 Retry with min-vmaf {self.next_vmaf}"),
            command=self.retry,
            fg_color="#006400",
            hover_color="#004d00"
        )
        self.btn_retry.pack(pady=5, fill="x", padx=20)

        self.btn_cancel = ctk.CTkButton(
            self.buttons_frame,
            text="❌ Cancelar procesamiento" if self.language == "es" else "❌ Cancel processing",
            fg_color="red",
            hover_color="#B22222",
            command=self.cancel
        )
        self.btn_cancel.pack(pady=5, fill="x", padx=20)

        self.update_countdown()
    
    def get_message_text(self):
        if self.language == "es":
            return (f"⚠️ Para el archivo:\n"
                   f"{os.path.basename(self.file_path)}\n"
                   f"no se encontró un CRF adecuado con min-vmaf {self.current_vmaf}.")
        else:
            return (f"⚠️ For the file:\n"
                   f"{os.path.basename(self.file_path)}\n"
                   f"a suitable CRF was not found with min-vmaf {self.current_vmaf}.")

    def get_countdown_text(self):
        if self.language == "es":
            return f"⏱️ Reintentando con min-vmaf {self.next_vmaf} en {self.countdown} segundos..."
        else:
            return f"⏱️ Retrying with min-vmaf {self.next_vmaf} in {self.countdown} seconds..."

    def update_countdown(self):
        if self.countdown > 0:
            self.countdown_label.configure(text=self.get_countdown_text())
            self.countdown -= 1
            self.after(1000, self.update_countdown)
        else:
            self.retry()

    def use_crf(self):
        self.callback("use_crf")
        self.destroy()

    def retry(self):
        self.callback("retry")
        self.destroy()

    def cancel(self):
        self.callback("cancel")
        self.destroy()

class ReencodeConfirmPopup(ctk.CTkToplevel):
    def __init__(self, master, file_path, callback):
        super().__init__(master)
        self.callback = callback
        self.countdown = 30
        self.file_path = file_path
        self.language = master.language  # Obtener el idioma de la ventana principal

        # Configurar título e icono
        self.title(
            "Error de procesamiento detectado" if self.language == "es" else 
            "Processing error detected"
        )
        

        self.geometry("420x320")
        self.grab_set()

        # Icono de advertencia
        self.label_icon = ctk.CTkLabel(
            self,
            text="⚠️",
            font=ctk.CTkFont(size=48)
        )
        self.label_icon.pack(pady=(15, 0))

        # Mensaje informativo
        self.label_msg = ctk.CTkLabel(
            self,
            text=self.get_message_text(),
            wraplength=380,
            justify="center",
            font=ctk.CTkFont(size=12)
        )
        self.label_msg.pack(pady=(10, 15))

        # Label para el countdown
        self.countdown_label = ctk.CTkLabel(
            self, 
            text=self.get_countdown_text(),
            font=ctk.CTkFont(weight="bold")
        )
        self.countdown_label.pack(pady=(15, 10))

        # Frame para botones
        self.buttons_frame = ctk.CTkFrame(self)
        self.buttons_frame.pack(pady=10, fill="x", expand=True)

        self.btn_yes = ctk.CTkButton(
            self.buttons_frame,
            text="✅ Sí, limpiar attachments" if self.language == "es" else "✅ Yes, clean attachments",
            command=self.confirm_reencode,
            fg_color="#006400",
            hover_color="#004d00"
        )
        self.btn_yes.pack(side="left", pady=5, padx=20, fill="x", expand=True)

        self.btn_no = ctk.CTkButton(
            self.buttons_frame,
            text="❌ No, omitir archivo" if self.language == "es" else "❌ No, skip file",
            command=self.skip_file,
            fg_color="#B22222",
            hover_color="#8B0000"
        )
        self.btn_no.pack(side="right", pady=5, padx=20, fill="x", expand=True)

        self.update_countdown()

    def get_message_text(self):
        if self.language == "es":
            return (
                f"Se ha detectado un error al procesar el archivo:\n"
                f"{os.path.basename(self.file_path)}\n\n"
                f"El error parece estar relacionado con metadatos o attachments.\n"
                f"¿Desea crear una versión sin attachments\n"
                f"y procesar con ella para resolver el problema?"
            )
        else:
            return (
                f"An error was detected while processing the file:\n"
                f"{os.path.basename(self.file_path)}\n\n"
                f"The error appears to be related to metadata or attachments.\n"
                f"Would you like to create a version without attachments\n"
                f"and process with it to solve the problem?"
            )

    def get_countdown_text(self):
        if self.language == "es":
            return f"⏱️ Limpieza automática en {self.countdown} segundos..."
        else:
            return f"⏱️ Automatic cleaning in {self.countdown} seconds..."

    def update_countdown(self):
        if self.countdown > 0:
            self.countdown_label.configure(text=self.get_countdown_text())
            self.countdown -= 1
            self.after(1000, self.update_countdown)
        else:
            self.confirm_reencode()

    def confirm_reencode(self):
        self.callback(True)
        self.destroy()

    def skip_file(self):
        self.callback(False)
        self.destroy()

class AV1EncoderApp(ctk.CTk):
    def __init__(self):
        super().__init__()
        self.title("AB-AV1 GUI - Fluent Style")
        self.geometry("900x900")

        # Variables de interfaz
        self.selected_files = []
        self.processing_thread = None
        self.stop_processing = False
        self.last_processed_file = None
        self.last_vmaf_value = None
        self.last_preset_value = None
        self.language = "es"  # Idioma inicial

        # Añadir estas líneas después de la inicialización de otras variables
        self.pending_renames = 0
        self.exit_requested = False
        
        # Añadir este protocolo para controlar el cierre de la ventana
        self.protocol("WM_DELETE_WINDOW", self.on_closing)

        # Frame principal
        self.main_frame = ctk.CTkFrame(self, corner_radius=15)
        self.main_frame.pack(padx=20, pady=20, fill="both", expand=True)

        # Título principal
        title_label = ctk.CTkLabel(
            self.main_frame,
            text="AB-AV1 Encoding Interface",
            font=ctk.CTkFont(size=20, weight="bold")
        )
        title_label.grid(row=0, column=0, columnspan=2, pady=(10, 10))

        # Botones de selección
        self.btn_select_file = ctk.CTkButton(
            self.main_frame, text="📁 Seleccionar Archivo",
            command=self.select_file
        )
        self.btn_select_file.grid(row=1, column=0, padx=10, pady=10, sticky="ew")
        CTkToolTip(self.btn_select_file, "Selecciona un único archivo para procesar")

        self.btn_select_folder = ctk.CTkButton(
            self.main_frame, text="📂 Seleccionar Carpeta",
            command=self.select_folder
        )
        self.btn_select_folder.grid(row=1, column=1, padx=10, pady=10, sticky="ew")
        CTkToolTip(self.btn_select_folder, "Selecciona una carpeta para procesar todos los videos")

        # Lista de archivos
        self.file_listbox = ctk.CTkTextbox(self.main_frame, height=150)
        self.file_listbox.grid(row=2, column=0, columnspan=2, padx=10, pady=10, sticky="nsew")
        self.file_listbox.configure(state="disabled")
        CTkToolTip(self.file_listbox, "Lista de archivos seleccionados")

        # Opción CPU/GPU
        self.device_var = ctk.StringVar(value="cpu")
        self.option_device = ctk.CTkOptionMenu(
            self.main_frame, values=["cpu", "gpu"], variable=self.device_var
        )
        self.option_device.grid(row=3, column=0, padx=10, pady=10, sticky="ew")
        self.label_device = ctk.CTkLabel(
            self.main_frame, text="🖥️ Dispositivo de procesamiento"
        )
        self.label_device.grid(row=3, column=1, padx=10, pady=10, sticky="w")
        CTkToolTip(self.option_device, "GPU acelera el proceso si hay tarjeta compatible")

        # Preset
        self.preset_var = ctk.StringVar(value="8")
        self.entry_preset = ctk.CTkEntry(self.main_frame, textvariable=self.preset_var)
        self.entry_preset.grid(row=4, column=0, padx=10, pady=10, sticky="ew")
        self.label_preset = ctk.CTkLabel(self.main_frame, text="⚙️ Preset (0-13)")
        self.label_preset.grid(row=4, column=1, padx=10, pady=10, sticky="w")
        CTkToolTip(self.entry_preset, "Mayor valor: menos calidad, más rápido")

        # min-vmaf
        self.vmaf_var = ctk.StringVar(value="99")
        self.entry_vmaf = ctk.CTkEntry(self.main_frame, textvariable=self.vmaf_var)
        self.entry_vmaf.grid(row=5, column=0, padx=10, pady=10, sticky="ew")
        self.label_vmaf = ctk.CTkLabel(self.main_frame, text="📊 min-vmaf (objetivo)")
        self.label_vmaf.grid(row=5, column=1, padx=10, pady=10, sticky="w")
        CTkToolTip(self.entry_vmaf, "Valor de calidad objetivo (0-100)")

        # Barra de progreso del archivo actual con etiqueta
        self.progress_frame_file = ctk.CTkFrame(self.main_frame)
        self.progress_frame_file.grid(row=6, column=0, columnspan=2, padx=10, pady=10, sticky="ew")
        
        # Etiqueta de texto encima de la barra
        self.progress_label_file_text = ctk.CTkLabel(self.progress_frame_file, text="Progreso del archivo actual:")
        self.progress_label_file_text.pack(anchor="w", padx=5, pady=(0, 5))
        
        # Frame para contener la barra y el porcentaje
        self.progress_bar_frame_file = ctk.CTkFrame(self.progress_frame_file)
        self.progress_bar_frame_file.pack(fill="x", expand=True)
        
        self.progress_bar_file = ctk.CTkProgressBar(self.progress_bar_frame_file)
        self.progress_bar_file.pack(side="left", fill="x", expand=True, padx=(0, 10))
        self.progress_bar_file.set(0)
        
        self.progress_label_file = ctk.CTkLabel(self.progress_bar_frame_file, text="0%")
        self.progress_label_file.pack(side="right")

        # Barra de progreso total con etiqueta
        self.progress_frame_total = ctk.CTkFrame(self.main_frame)
        self.progress_frame_total.grid(row=7, column=0, columnspan=2, padx=10, pady=10, sticky="ew")
        
        # Etiqueta de texto encima de la barra
        self.progress_label_total_text = ctk.CTkLabel(self.progress_frame_total, text="Progreso total:")
        self.progress_label_total_text.pack(anchor="w", padx=5, pady=(0, 5))
        
        # Frame para contener la barra y el porcentaje
        self.progress_bar_frame_total = ctk.CTkFrame(self.progress_frame_total)
        self.progress_bar_frame_total.pack(fill="x", expand=True)
        
        self.progress_bar_total = ctk.CTkProgressBar(self.progress_bar_frame_total)
        self.progress_bar_total.pack(side="left", fill="x", expand=True, padx=(0, 10))
        self.progress_bar_total.set(0)
        
        self.progress_label_total = ctk.CTkLabel(self.progress_bar_frame_total, text="0%")
        self.progress_label_total.pack(side="right")

        # Botones iniciar/cancelar
        self.btn_start = ctk.CTkButton(
            self.main_frame, text="▶️ Comenzar",
            fg_color="#006400",
            hover_color="#004d00",
            command=self.start_processing
        )
        self.btn_start.grid(row=8, column=0, padx=10, pady=10, sticky="ew")
        CTkToolTip(self.btn_start, "Inicia el proceso")

        self.btn_cancel = ctk.CTkButton(
            self.main_frame, text="⏹️ Cancelar",
            fg_color="#B22222", hover_color="#8B0000",
            command=self.cancel_processing
        )
        self.btn_cancel.grid(row=8, column=1, padx=10, pady=10, sticky="ew")
        CTkToolTip(self.btn_cancel, "Detiene el proceso actual")

        # Cuadro de logs
        self.log_textbox = ctk.CTkTextbox(self.main_frame, height=250)
        self.log_textbox.grid(row=9, column=0, columnspan=2, padx=10, pady=10, sticky="nsew")
        self.log_textbox.configure(state="disabled")
        CTkToolTip(self.log_textbox, "Registro de actividad")

        # Configurar grid
        self.main_frame.grid_rowconfigure(2, weight=1)
        self.main_frame.grid_rowconfigure(9, weight=1)
        self.main_frame.grid_columnconfigure(0, weight=1)
        self.main_frame.grid_columnconfigure(1, weight=1)

        # Menú desplegable para seleccionar el modo de apariencia
        self.appearance_var = ctk.StringVar(value="Dark")
        self.option_appearance = ctk.CTkOptionMenu(
            self.main_frame, values=["Light", "Dark", "System"],
            variable=self.appearance_var, command=self.change_appearance_mode
        )
        self.option_appearance.grid(row=10, column=0, padx=10, pady=10, sticky="ew")
        self.label_appearance = ctk.CTkLabel(self.main_frame, text="🌗 Modo de apariencia")
        self.label_appearance.grid(row=10, column=1, padx=10, pady=10, sticky="w")

        # Botón para cambiar el idioma
        self.btn_language = ctk.CTkButton(
            self.main_frame, text="🌐 Cambiar idioma",
            command=self.toggle_language
        )
        self.btn_language.grid(row=11, column=0, columnspan=2, padx=10, pady=10, sticky="ew")

        # Mensaje de bienvenida
        self.append_log("🎬 Bienvenido a AB-AV1 GUI", "welcome")
        self.append_log("Selecciona archivos o carpetas para comenzar", "info")

    def change_appearance_mode(self, new_appearance_mode):
        ctk.set_appearance_mode(new_appearance_mode)

    def toggle_language(self):
        if self.language == "es":
            self.language = "en"
            self.update_language("en")
        else:
            self.language = "es"
            self.update_language("es")

    def update_language(self, lang):
        if lang == "en":
            self.btn_select_file.configure(text="📁 Select File")
            self.btn_select_folder.configure(text="📂 Select Folder")
            self.label_device.configure(text="🖥️ Processing Device")
            self.label_preset.configure(text="⚙️ Preset (0-13)")
            self.label_vmaf.configure(text="📊 min-vmaf (target)")
            self.progress_label_file_text.configure(text="Current file progress:")
            self.progress_label_total_text.configure(text="Total progress:")
            self.btn_start.configure(text="▶️ Start")
            self.btn_cancel.configure(text="⏹️ Cancel")
            self.label_appearance.configure(text="🌗 Appearance Mode")
            self.btn_language.configure(text="🌐 Change Language")
            self.append_log("🎬 Welcome to AB-AV1 GUI", "welcome")
            self.append_log("Select files or folders to begin", "info")
        else:
            self.btn_select_file.configure(text="📁 Seleccionar Archivo")
            self.btn_select_folder.configure(text="📂 Seleccionar Carpeta")
            self.label_device.configure(text="🖥️ Dispositivo de procesamiento")
            self.label_preset.configure(text="⚙️ Preset (0-13)")
            self.label_vmaf.configure(text="📊 min-vmaf (objetivo)")
            self.progress_label_file_text.configure(text="Progreso del archivo actual:")
            self.progress_label_total_text.configure(text="Progreso total:")
            self.btn_start.configure(text="▶️ Comenzar")
            self.btn_cancel.configure(text="⏹️ Cancelar")
            self.label_appearance.configure(text="🌗 Modo de apariencia")
            self.btn_language.configure(text="🌐 Cambiar idioma")
            self.append_log("🎬 Bienvenido a AB-AV1 GUI", "welcome")
            self.append_log("Selecciona archivos o carpetas para comenzar", "info")

    def update_progress_file(self, value):
        def update():
            self.progress_bar_file.set(value)
            percentage = int(value * 100)
            self.progress_label_file.configure(text=f"{percentage}%")
        self.progress_bar_file.after(0, update)

    def update_progress_total(self, value):
        def update():
            self.progress_bar_total.set(value)
            percentage = int(value * 100)
            self.progress_label_total.configure(text=f"{percentage}%")
        self.progress_bar_total.after(0, update)

    # --- Resto del código igual; solo cambian estilos y pequeños detalles. ---
    def format_log_message(self, message, type="default"):
        prefix = ""
        if type == "info":
            prefix = "ℹ️ "
        elif type == "error":
            prefix = "❌ "
        elif type == "success":
            prefix = "✅ "
        elif type == "warning":
            prefix = "⚠️ "
        elif type == "welcome":
            prefix = "👋 "
        elif type == "process":
            prefix = "🔄 "
        elif type == "encoding":
            prefix = "🎬 "
        elif type == "complete":
            prefix = "🏁 "
        elif type == "vmaf":
            prefix = "📊 "
        elif type == "rename":
            prefix = "📝 "
        elif type == "cmd":
            prefix = "💻 "

        if "[INFO" in message or "[ERROR" in message or "[WARNING" in message:
            if "encoding sample" in message:
                return f"🔍 Encode de muestra: {self.extract_sample_info(message)}"
            elif "vmaf" in message.lower():
                return f"📊 VMAF: {self.extract_vmaf_info(message)}"
            elif "sample" in message and "VMAF" in message:
                return f"📈 Muestra: {self.extract_sample_vmaf_info(message)}"
            elif "crf" in message and "VMAF" in message and "video stream size" in message:
                return f"🎯 Resumen CRF: {self.extract_crf_summary(message)}"
            elif "Failed to find" in message:
                return f"❌ ERROR: No se encontró un CRF adecuado"
        return f"{prefix}{message}"

    def extract_sample_info(self, message):
        match = re.search(r"encoding sample (\d+/\d+) crf (\d+)", message)
        if match:
            sample, crf = match.groups()
            return f"Muestra {sample}, CRF {crf}"
        return message

    def extract_vmaf_info(self, message):
        match = re.search(r"vmaf (.*?) vs reference (.*?)$", message)
        if match:
            output, reference = match.groups()
            output = os.path.basename(output)
            reference = os.path.basename(reference)
            return f"Comparando {output}"
        return message

    def extract_sample_vmaf_info(self, message):
        match = re.search(r"sample (\d+/\d+) crf (\d+) VMAF ([\d.]+) \((\d+)%\)", message)
        if match:
            sample, crf, vmaf, progress = match.groups()
            return f"Muestra {sample}, CRF {crf}, VMAF {vmaf} (Progreso: {progress}%)"
        return message

    def extract_crf_summary(self, message):
        match = re.search(
            r"crf (\d+) VMAF ([\d.]+) predicted video stream size ([\d.]+) MiB \((\d+)%\) taking (.*?)$",
            message
        )
        if match:
            crf, vmaf, size, progress, time = match.groups()
            return f"CRF {crf}, VMAF {vmaf}, Tamaño {size} MiB, Tiempo {time}"
        return message

    def append_log(self, message, type="default"):
        def update():
            self.log_textbox.configure(state="normal")
            formatted_message = self.format_log_message(message, type)
            self.log_textbox.insert("end", formatted_message + "\n")
            self.log_textbox.configure(state="disabled")
            self.log_textbox.see("end")
        self.log_textbox.after(0, update)

    def select_file(self):
        path = fd.askopenfilename(
            title="Seleccionar Archivo",
            filetypes=[("Archivos de video", "*.mp4 *.mkv *.avi *.mov *.webm")]
        )
        if path:
            self.selected_files = [path]
            self.update_file_listbox()
            self.append_log(f"Archivo seleccionado: {path}", "info")

    def select_folder(self):
        folder_path = fd.askdirectory(title="Seleccionar Carpeta de Entrada")
        if folder_path:
            self.selected_files = self.scan_directory(folder_path)
            self.update_file_listbox()
            self.append_log(f"Carpeta seleccionada: {folder_path}", "info")
            self.append_log(f"Archivos encontrados: {len(self.selected_files)}", "info")

    def scan_directory(self, directory):
        file_list = []
        for root, dirs, files in os.walk(directory):
            for file in files:
                if file.lower().endswith(('.mp4', '.mkv', '.avi', '.mov', '.webm')):
                    file_list.append(os.path.join(root, file))

        # Conjuntos para almacenar archivos a ignorar
        processed_files = set()
        original_files = set()

        # Paso 1: Identificar todos los archivos que parecen ser versiones procesadas
        for file_path in file_list:
            filename = os.path.basename(file_path)
            # Detectar archivos que terminan con .av1.mkv
            if filename.endswith(".av1.mkv"):
                processed_files.add(filename)
                # Identificar el nombre original
                base = filename[:-8]  # Quitar ".av1.mkv"
                for ext in ['.mp4', '.mkv', '.avi', '.mov', '.webm']:
                    original_name = base + ext
                    original_files.add(original_name)
            
            # Detectar archivos con formato VMAF y Preset (ej: .av1-VMAF95-P8.mkv)
            if re.search(r'\.av1-VMAF\d+-P\d+\.mkv$', filename):
                processed_files.add(filename)
                # Extraer el nombre base sin el sufijo VMAF
                base = re.sub(r'\.av1-VMAF\d+-P\d+\.mkv$', '', filename)
                # Buscar el archivo original correspondiente
                for ext in ['.mp4', '.mkv', '.avi', '.mov', '.webm']:
                    original_name = base + ext
                    original_files.add(original_name)

        # Crear la lista de archivos a ignorar (tanto originales con versión AV1 como los AV1 mismos)
        ignore_set = processed_files.union(original_files)
        
        # Filtrar la lista original para excluir todos los archivos ya procesados o sus originales
        filtered_list = []
        for file_path in file_list:
            filename = os.path.basename(file_path)
            if filename not in ignore_set:
                filtered_list.append(file_path)
        
        return filtered_list

    def update_file_listbox(self):
        """Actualiza el cuadro de texto que muestra todos los archivos seleccionados"""
        self.file_listbox.configure(state="normal")
        self.file_listbox.delete("1.0", "end")
        
        if not self.selected_files:
            self.file_listbox.insert("end", "No hay archivos seleccionados")
        else:
            self.file_listbox.insert("end", f"Total: {len(self.selected_files)} archivo(s)\n")
            for i, file_path in enumerate(self.selected_files):
                # Extraer solo el nombre del archivo para una visualización más limpia
                filename = os.path.basename(file_path)
                self.file_listbox.insert("end", f"{i+1}. {filename}\n")
        
        self.file_listbox.configure(state="disabled")

    def get_vmaf_choice(self, file_path, current_vmaf):
        q = Queue()

        def on_popup_result(result):
            q.put(result)

        self.after(0, lambda: VmafPopup(self, file_path, current_vmaf, on_popup_result))
        return q.get()

    def start_processing(self):
        if not self.selected_files:
            mb.showwarning("Atención", "⚠️ No hay archivos seleccionados")
            return

        try:
            preset = int(self.preset_var.get())
            initial_vmaf = int(self.vmaf_var.get())
            if preset < 0 or preset > 13:
                mb.showwarning("Error de validación", "⚠️ El preset debe estar entre 0 y 13")
                return
            if initial_vmaf < 0 or initial_vmaf > 100:
                mb.showwarning("Error de validación", "⚠️ El valor min-vmaf debe estar entre 0 y 100")
                return
        except ValueError:
            mb.showerror("Error", "❌ Preset y min-vmaf deben ser números enteros")
            return

        self.stop_processing = False
        self.btn_start.configure(state="disabled")
        self.append_log("Inicio del procesamiento...", "process")
        self.processing_thread = threading.Thread(
            target=self.process_files,
            args=(preset, initial_vmaf, self.device_var.get())
        )
        self.processing_thread.start()

    def cancel_processing(self):
        self.stop_processing = True
        self.btn_start.configure(state="normal")
        self.append_log("Procesamiento cancelado por el usuario", "warning")

    def process_files(self, preset, initial_vmaf, device):
        # Inicializar diccionario para mapeo de archivos
        self.file_mapping = None
        
        total_files = len(self.selected_files)
        for i, file_path in enumerate(self.selected_files):
            if self.stop_processing:
                break
                
            filename = os.path.basename(file_path)
            self.append_log(f"Procesando archivo ({i+1}/{total_files}): {filename}", "process")
            
            # Verificar si el archivo tiene caracteres especiales
            if any(char in filename for char in ['«', '»', '・', '～', '…', ''', ''', '"', '"', '—']):
                # Crear copia con nombre simplificado
                preprocessed_file = self.preprocess_file_name(file_path)
                processed_ok = self.process_single_file(preprocessed_file, preset, initial_vmaf, device)
            else:
                # Procesar directamente si no tiene caracteres especiales
                processed_ok = self.process_single_file(file_path, preset, initial_vmaf, device)
            
            # Verificar que tenemos toda la información necesaria para el renombrado
            if processed_ok and self.last_processed_file:
                vmaf_value = self.last_vmaf_value if self.last_vmaf_value else str(initial_vmaf)
                preset_value = self.last_preset_value if self.last_preset_value else preset
                
                # Incrementar contador de renombrados pendientes
                self.pending_renames += 1
                
                self.append_log(
                    f"⏱️ Programando renombrado en 15 segundos con VMAF {vmaf_value} y Preset {preset_value}",
                    "info"
                )
                threading.Timer(
                    15.0, self.rename_file_with_vmaf,
                    args=[self.last_processed_file, vmaf_value, preset_value]
                ).start()
                
            # Limpiar archivos temporales si es necesario
            if self.file_mapping and os.path.exists(self.file_mapping['simplified_path']):
                try:
                    # No eliminar el archivo simplificado hasta después del renombrado
                    pass
                except:
                    self.append_log("No se pudo eliminar el archivo temporal", "warning")

            # Actualizar el progreso total
            self.update_progress_total((i + 1) / total_files)

        self.btn_start.configure(state="normal")
        if not self.stop_processing:
            mb.showinfo("Finalizado", "✅ Se completó el procesamiento de los archivos.")
            self.append_log("Procesamiento completado", "complete")
        else:
            self.append_log("Procesamiento detenido", "warning")

    def rename_file_with_vmaf(self, output_file, vmaf_value, preset):
        try:
            # Buscar el archivo más reciente
            directory = os.path.dirname(output_file)
            self.append_log(f"Buscando archivo más reciente en: {directory}", "info")
            
            # Esperamos primero a que se complete la escritura del archivo
            time.sleep(3)
            
            # Buscar el archivo AV1 más reciente
            av1_files = []
            for file in os.listdir(directory):
                if file.endswith('.av1.mkv'):
                    file_path = os.path.join(directory, file)
                    mod_time = os.path.getmtime(file_path)
                    av1_files.append((file_path, mod_time, file))
                    self.append_log(f"Encontrado archivo AV1: {file}", "debug")
            
            if not av1_files:
                self.append_log("No se encontraron archivos .av1.mkv en el directorio", "error")
                self.pending_renames -= 1
                return False
            
            # Ordenar por tiempo (el más reciente primero)
            av1_files.sort(key=lambda x: x[1], reverse=True)
            newest_file_path = av1_files[0][0]
            newest_file_name = av1_files[0][2]
            
            self.append_log(f"Usando archivo más reciente: {newest_file_name}", "success")
            
            # Determinar el nombre base para el resultado final
            if self.file_mapping:
                # Si tenemos un mapeo de archivo original, usarlo para el nombre final
                original_name = self.file_mapping['original_name']
                name_base, _ = os.path.splitext(original_name)
                self.append_log(f"Usando nombre original: {name_base}", "info")
            else:
                # Si no hay mapeo, usar el nombre del archivo procesado
                name_base, _ = os.path.splitext(newest_file_name)
                if name_base.endswith('.av1'):
                    name_base = name_base[:-4]
                
                # Limpiar cualquier sufijo VMAF existente
                if "-VMAF" in name_base:
                    name_base = name_base.split("-VMAF")[0]
            
            # Crear el nombre final con VMAF y Preset
            final_name = f"{name_base}.av1-VMAF{int(float(vmaf_value))}-P{preset}.mkv"
            final_path = os.path.join(directory, final_name)
            
            self.append_log(f"Renombrando a: {final_name}", "info")
            
            # Renombrar el archivo
            try:
                if os.path.exists(final_path):
                    os.remove(final_path)
                    self.append_log("Archivo destino existente eliminado", "info")
                
                shutil.move(newest_file_path, final_path)
                self.append_log(f"✅ Archivo renombrado con éxito a: {final_name}", "success")
                
                # Limpiar archivos temporales si existen
                if self.file_mapping and os.path.exists(self.file_mapping['simplified_path']):
                    try:
                        os.remove(self.file_mapping['simplified_path'])
                        self.append_log("Archivo temporal eliminado", "info")
                    except:
                        self.append_log("No se pudo eliminar el archivo temporal", "warning")
                
                self.pending_renames -= 1
                return True
            except Exception as e:
                self.append_log(f"Error al renombrar: {str(e)}", "error")
                self.pending_renames -= 1
                return False
                
        except Exception as e:
            self.append_log(f"Error general en renombrado: {str(e)}", "error")
            self.pending_renames -= 1
            return False
    
    def similar_filenames(self, name1, name2):
        """
        Compara dos nombres de archivo para determinar si son similares,
        especialmente útil para manejar caracteres especiales como « y »
        """
        # Eliminar extensiones para comparar solo nombres base
        base1 = os.path.splitext(name1)[0]
        base2 = os.path.splitext(name2)[0]
        
        # Normalizar caracteres especiales (convertir acentos, etc.)
        # Podría ser necesario usar unicodedata pero por simplicidad primero intentamos así
        
        # 1. Verificar longitud similar
        if abs(len(base1) - len(base2)) > 3:
            return False
            
        # 2. Buscar caracteres especiales comunes en nombres de anime
        special_chars = ['«', '»', '・', '～', '…', ''', ''', '"', '"', '—']
        for char in special_chars:
            if char in base1 or char in base2:
                # Si alguno contiene caracter especial, flexibilizar comparación
                return self.flexible_comparison(base1, base2)
        
        # 3. Para casos donde difieren solo en números
        if all(c1.isdigit() == c2.isdigit() for c1, c2 in zip(base1, base2)):
            digits_only1 = ''.join(c for c in base1 if c.isdigit())
            digits_only2 = ''.join(c for c in base2 if c.isdigit())
            if digits_only1 == digits_only2:
                # Verificar que el resto del texto es igual
                text1 = ''.join(c for c in base1 if not c.isdigit())
                text2 = ''.join(c for c in base2 if not c.isdigit())
                return text1 == text2
                
        # 4. Comparación simple
        return base1 in base2 or base2 in base1

    def flexible_comparison(self, name1, name2):
        """Comparación más flexible para nombres con caracteres especiales"""
        # Eliminar caracteres problemáticos y comparar
        chars_to_remove = ['«', '»', '・', '～', '…', ''', ''', '"', '"', '—', 'Â', ' ']
        clean1 = name1
        clean2 = name2
        
        for c in chars_to_remove:
            clean1 = clean1.replace(c, '')
            clean2 = clean2.replace(c, '')
        
        # Si después de la limpieza son similares
        return clean1 == clean2 or clean1 in clean2 or clean2 in clean1

    def clean_mkv_file(self, file_path):
        """Elimina los attachments de un archivo MKV pero preserva capítulos y metadatos esenciales"""
        try:
            self.append_log(f"🧹 Limpiando attachments del archivo {os.path.basename(file_path)}...", "info")
            
            # Crear nombre para archivo temporal
            dirname = os.path.dirname(file_path)
            basename = os.path.basename(file_path)
            name, ext = os.path.splitext(basename)
            cleaned_file = os.path.join(dirname, f"{name}.clean{ext}")
            
            # Comando para extraer todo excepto los attachments
            # Incluimos -map_chapters 0 para mantener los capítulos y -map_metadata:g 0 para metadatos globales
            cmd = [
                "ffmpeg", "-y", "-i", file_path,
                "-map", "0:v", "-c:v", "copy",  # Copia el video sin recodificar
                "-map", "0:a", "-c:a", "copy",  # Copia todas las pistas de audio
                "-map", "0:s?", "-c:s", "copy", # Copia todos los subtítulos si existen
                "-map_chapters", "0",           # Copia los capítulos
                "-map_metadata:g", "0",         # Copia los metadatos globales
                # No incluimos -map 0:t que serían los attachments
                cleaned_file
            ]
            
            self.append_log(f"Ejecutando limpieza: ffmpeg [...] {os.path.basename(cleaned_file)}", "cmd")
            
            # Ejecutar el comando
            process = subprocess.Popen(
                cmd,
                stdout=subprocess.PIPE,
                stderr=subprocess.STDOUT,
                text=True,
                errors='replace'
            )
            
            # Mostrar salida
            for line in iter(process.stdout.readline, ""):
                if "%" in line and "time=" in line:  # Solo mostrar líneas de progreso principales
                    self.append_log(f"⏳ Limpiando: {line.strip()}", "info")
            
            exit_code = process.wait()
            
            if exit_code != 0:
                self.append_log(f"❌ Error al limpiar el archivo: código {exit_code}", "error")
                if os.path.exists(cleaned_file):
                    os.remove(cleaned_file)
                return None
            
            if os.path.exists(cleaned_file) and os.path.getsize(cleaned_file) > 1024*1024:
                self.append_log(f"✅ Archivo limpiado correctamente: {os.path.basename(cleaned_file)}", "success")
                return cleaned_file
            else:
                self.append_log("❌ Archivo de salida no válido o demasiado pequeño", "error")
                if os.path.exists(cleaned_file):
                    os.remove(cleaned_file)
                return None
        
        except Exception as e:
            self.append_log(f"❌ Error durante la limpieza del archivo: {str(e)}", "error")
            return None

    def process_single_file(self, file_path, preset, initial_vmaf, device):
        current_vmaf = initial_vmaf
        self.update_progress_file(0)
        final_vmaf = None
        output_file = None
        cleaned_file = None
        attempt_with_cleaned_file = False
        
        while not self.stop_processing:
            try:
                # Determinar qué archivo usar
                input_file = cleaned_file if attempt_with_cleaned_file else file_path
                
                # Comando ab-av1
                cmd = [
                    "ab-av1", "auto-encode",
                    "-i", input_file,
                    "--preset", str(preset),
                    "--min-vmaf", str(current_vmaf)
                ]
                
                # Configuración del dispositivo
                if device.lower() == "gpu":
                    cmd.append("--gpu")
                
                self.append_log(f"Ejecutando: {' '.join(cmd)}", "cmd")

                crf_not_found = False
                vmaf_values = []
                error_detected = False

                # Ejecutar proceso ab-av1
                process = subprocess.Popen(
                    cmd, 
                    stdout=subprocess.PIPE, 
                    stderr=subprocess.STDOUT, 
                    text=True,
                    errors='replace'
                )
                
                for line in iter(process.stdout.readline, ""):
                    if self.stop_processing:
                        process.kill()
                        break
                    
                    line = line.strip()
                    self.append_log(line)
                    
                    # Detección de errores específicos relacionados con attachments/metadatos
                    if any(error in line.lower() for error in [
                        "invalid default display window",
                        "incorrect codec parameters",
                        "exit code -1094995529",
                        "could not write header"
                    ]):
                        error_detected = True
                    
                    # Detección de archivo de salida
                    if ("ab_av1::command::encode" in line and
                        "encoding" in line and
                        ".av1.mkv" in line):
                        match = re.search(r'encoding\s+(.+?\.av1\.mkv)', line)
                        if match:
                            output_path = match.group(1).strip()
                            
                            # Intentar normalizar la codificación
                            try:
                                # Intentar diferentes codificaciones
                                for encoding in ['utf-8', 'latin1', 'cp1252']:
                                    try:
                                        output_path = output_path.encode(encoding).decode('utf-8')
                                        break
                                    except:
                                        continue
                            except:
                                pass
                                
                            if os.path.isabs(output_path):
                                output_file = output_path
                            else:
                                dir_name = os.path.dirname(input_file)
                                output_file = os.path.join(dir_name, output_path)
                                
                            self.append_log(f"Archivo de salida detectado: {output_file}", "info")
                    
                    # Detección VMAF final
                    if "Final VMAF" in line:
                        match = re.search(r'Final VMAF: ([\d.]+)', line)
                        if match:
                            final_vmaf = match.group(1)
                            self.append_log(f"🎯 VMAF final conseguido: {final_vmaf}", "vmaf")
                    
                    # Colección de valores VMAF
                    if "VMAF" in line and "crf" in line:
                        match = re.search(r'crf \d+ VMAF ([\d.]+)', line)
                        if match:
                            vmaf_values.append(float(match.group(1)))
                    
                    # Actualización de progreso basada en los mensajes de fps
                    if "ab_av1::command::encode" in line and "%, " in line and "fps, eta" in line:
                        match = re.search(r'(\d+)%, \d+ fps, eta', line)
                        if match:
                            percentage = int(match.group(1)) / 100.0
                            self.update_progress_file(percentage)
                    
                    # También mantener la detección de progreso anterior como respaldo
                    m = re.search(r'\((\d+)%\)', line)
                    if m:
                        percentage = int(m.group(1)) / 100.0
                        self.update_progress_file(percentage)
                    
                    # Detección de CRF no encontrado - AQUÍ ESTÁ EL PROBLEMA
                    if "Failed to find a suitable crf" in line:
                        crf_not_found = True
                        self.append_log("⚠️ No se encontró un CRF adecuado para el VMAF objetivo", "warning")

                # Esperar a que termine el proceso
                exit_code = process.wait()
                
                # AQUÍ ES DONDE NECESITAMOS LA CORRECCIÓN
                # CRF no encontrado debe tener prioridad sobre otros errores
                if crf_not_found:
                    user_choice = self.get_vmaf_choice(file_path, current_vmaf)
                    if user_choice == "use_crf":
                        self.append_log("👍 Usuario optó por usar el CRF encontrado", "info")
                        if vmaf_values:
                            final_vmaf = str(vmaf_values[-1])
                        break
                    elif user_choice == "cancel":
                        self.append_log("⛔ Procesamiento cancelado por el usuario", "warning")
                        self.stop_processing = True
                        return False
                    elif user_choice == "retry":
                        current_vmaf -= 1
                        if current_vmaf < 1:
                            self.append_log("⚠️ min-vmaf ha bajado de 1, se cancela el procesamiento", "warning")
                            return False
                        self.append_log(f"🔄 Reintentando con min-vmaf {current_vmaf}", "info")
                        self.update_progress_file(0)
                        continue
                
                # Si hay error de metadatos
                elif exit_code != 0 and error_detected:
                    self.append_log("⚠️ Detectado error relacionado con attachments o metadatos", "warning")
                    
                    # Preguntar al usuario si quiere intentar recodificar sin attachments
                    q = Queue()
                    
                    def on_reencode_decision(result):
                        q.put(result)
                    
                    # Actualizar mensaje en la ventana de confirmación
                    self.after(0, lambda: ReencodeConfirmPopup(self, file_path, on_reencode_decision))
                    
                    # Esperar la decisión del usuario
                    if q.get():  # Si el usuario confirmó o pasó el tiempo de espera
                        self.append_log("🔄 Preparando recodificación sin attachments...", "info")
                        return self.fallback_encode(file_path, preset, current_vmaf)
                    else:
                        self.append_log("⏭️ Omitiendo archivo por decisión del usuario", "warning")
                        return False
                
                # Si hubo otro tipo de error
                elif exit_code != 0:
                    self.append_log(f"❌ El proceso terminó con código de error: {exit_code}", "error")
                    return False
                    
                # Si hay valores VMAF pero no se detectó uno final
                if not final_vmaf and vmaf_values:
                    final_vmaf = str(sum(vmaf_values) / len(vmaf_values))
                    
            except Exception as e:
                self.append_log(f"Error al procesar {file_path}: {str(e)}", "error")
                return False

            # Procesamiento exitoso
            self.update_progress_file(1.0)
            self.append_log(f"✅ Archivo procesado correctamente: {os.path.basename(file_path)}", "success")
            
            if output_file and os.path.exists(output_file):
                # Calcular nombre final basado en el archivo original (no el limpio)
                original_basename = os.path.basename(file_path)
                original_name, _ = os.path.splitext(original_basename)
                
                # Asegurarse que el nombre del archivo de salida tenga la referencia correcta
                if attempt_with_cleaned_file:
                    # Si usamos archivo limpio, asegurarnos que el nombre final es correcto
                    output_dir = os.path.dirname(output_file)
                    corrected_output = os.path.join(output_dir, f"{original_name}.av1.mkv")
                    
                    if output_file != corrected_output:
                        try:
                            shutil.move(output_file, corrected_output)
                            output_file = corrected_output
                            self.append_log(f"Archivo renombrado: {os.path.basename(output_file)}", "info")
                        except Exception as e:
                            self.append_log(f"No se pudo renombrar archivo: {str(e)}", "warning")
                
                self.last_processed_file = output_file
                self.last_vmaf_value = final_vmaf
                self.last_preset_value = preset
                
                # Limpiar archivos temporales
                if cleaned_file and os.path.exists(cleaned_file):
                    try:
                        os.remove(cleaned_file)
                        self.append_log("🧹 Archivo temporal limpio eliminado", "info")
                    except:
                        self.append_log("⚠️ No se pudo eliminar el archivo temporal", "warning")
                
                return True
            else:
                self.append_log(f"⚠️ No se pudo encontrar el archivo de salida", "warning")
                return False

    def fallback_encode(self, file_path, preset, vmaf_target):
        """
        En lugar de codificar directamente a AV1, crea un archivo temporal 
        sin attachments y luego ejecuta ab-av1 con ese archivo.
        Mantiene todas las pistas de audio y subtítulos.
        """
        try:
            # Crear una copia limpia del archivo sin attachments
            self.append_log("🔄 Preparando archivo sin attachments para procesamiento...", "info")
            
            # Crear nombre para archivo temporal
            dirname = os.path.dirname(file_path)
            basename = os.path.basename(file_path)
            name, ext = os.path.splitext(basename)
            cleaned_file = os.path.join(dirname, f"{name}.clean{ext}")
            
            # Comando para extraer todo excepto los attachments
            # Usamos -map 0:v para todas las pistas de video
            # Usamos -map 0:a para todas las pistas de audio
            # Usamos -map 0:s? para todos los subtítulos si existen
            cmd = [
                "ffmpeg", "-y", "-i", file_path,
                "-map", "0:v", "-c:v", "copy",       # Copiar todas las pistas de video
                "-map", "0:a", "-c:a", "copy",       # Copiar todas las pistas de audio
                "-map", "0:s?", "-c:s", "copy",      # Copiar todos los subtítulos si existen
                "-map_chapters", "0",                # Copiar capítulos
                "-map_metadata:g", "0",              # Copiar metadatos globales
                # No incluimos -map 0:t que serían los attachments
                cleaned_file
            ]
            
            self.append_log(f"Ejecutando limpieza: ffmpeg [...] {os.path.basename(cleaned_file)}", "cmd")
            
            process = subprocess.Popen(
                cmd,
                stdout=subprocess.PIPE,
                stderr=subprocess.STDOUT,
                text=True,
                errors='replace'
            )
            
            # Mostrar progreso de la limpieza
            for line in iter(process.stdout.readline, ""):
                if self.stop_processing:
                    process.kill()
                    break
                    
                if "time=" in line:
                    self.append_log(f"⏳ Limpieza en progreso: {line.strip()}", "info")
            
            exit_code = process.wait()
            
            if exit_code != 0 or not os.path.exists(cleaned_file) or os.path.getsize(cleaned_file) < 1024*1024:
                self.append_log("❌ Error al limpiar el archivo. Intentando método alternativo preservando streams...", "warning")
                
                # Segundo intento: mantener el formato pero sin attachments
                # Detectar el formato del contenedor
                format_cmd = ["ffprobe", "-v", "error", "-show_entries", "format=format_name", "-of", "default=noprint_wrappers=1:nokey=1", file_path]
                try:
                    container_format = subprocess.check_output(format_cmd, text=True).strip()
                    self.append_log(f"Formato del contenedor detectado: {container_format}", "info")
                except:
                    container_format = "matroska"  # Fallback a MKV si no se puede detectar
                
                # Segundo intento: usar otro enfoque para excluir solo los attachments
                cmd2 = [
                    "ffmpeg", "-y", "-i", file_path
                ]
                
                # Agregar mapeo para cada tipo de stream excepto attachments
                cmd2.extend([
                    "-map", "0", 
                    "-map", "-0:t",              # Excluir solo los attachments
                    "-c", "copy",                # Copiar todos los streams
                    "-f", container_format,      # Usar el mismo formato de contenedor
                    cleaned_file
                ])
                
                self.append_log(f"Ejecutando limpieza alternativa: ffmpeg [...] {os.path.basename(cleaned_file)}", "cmd")
                
                process2 = subprocess.Popen(
                    cmd2,
                    stdout=subprocess.PIPE,
                    stderr=subprocess.STDOUT,
                    text=True,
                    errors='replace'
                )
                
                # Mostrar progreso de la limpieza
                for line in iter(process2.stdout.readline, ""):
                    if self.stop_processing:
                        process2.kill()
                        break
                        
                    if "time=" in line:
                        self.append_log(f"⏳ Limpieza alternativa en progreso: {line.strip()}", "info")
                
                exit_code2 = process2.wait()
                
                if exit_code2 != 0 or not os.path.exists(cleaned_file) or os.path.getsize(cleaned_file) < 1024*1024:
                    self.append_log("❌ Error en limpieza alternativa. Último intento con recodificación...", "warning")
                    
                    # Si falla, intentamos un método más agresivo: recodificando el video pero manteniendo múltiples streams
                    cmd3 = [
                        "ffmpeg", "-y", "-i", file_path,
                        "-map", "0:v", "-c:v", "libx264", "-crf", "18",  # Recodificar todas las pistas de video
                        "-map", "0:a", "-c:a", "copy",                   # Mantener todas las pistas de audio
                        "-map", "0:s?", "-c:s", "copy",                  # Mantener todos los subtítulos
                        "-map_chapters", "0",                            # Mantener capítulos
                        cleaned_file
                    ]
                    
                    self.append_log(f"Ejecutando recodificación: ffmpeg [...] {os.path.basename(cleaned_file)}", "cmd")
                    
                    process3 = subprocess.Popen(
                        cmd3,
                        stdout=subprocess.PIPE,
                        stderr=subprocess.STDOUT,
                        text=True,
                        errors='replace'
                    )
                    
                    # Mostrar progreso de la limpieza
                    for line in iter(process3.stdout.readline, ""):
                        if self.stop_processing:
                            process3.kill()
                            break
                            
                        if "time=" in line:
                            self.append_log(f"⏳ Recodificación en progreso: {line.strip()}", "info")
                    
                    exit_code3 = process3.wait()
                    
                    if exit_code3 != 0 or not os.path.exists(cleaned_file) or os.path.getsize(cleaned_file) < 1024*1024:
                        self.append_log("❌ Todos los intentos de limpieza del archivo fallaron", "error")
                        if os.path.exists(cleaned_file):
                            os.remove(cleaned_file)
                        return False
            
            # Ahora ejecutamos ab-av1 con el archivo limpio
            self.append_log("✅ Archivo temporal sin attachments creado correctamente", "success")
            
            # BUCLE para intentar diferentes valores de VMAF con el mismo archivo limpio
            current_vmaf = vmaf_target
            output_file = None
            final_vmaf = None
            vmaf_values = []
            selected_crf_vmaf = None  # Nuevo: almacena el VMAF del CRF seleccionado para la codificación
            encoding_started = False  # Nuevo: indica si la codificación ha comenzado
            
            while not self.stop_processing and current_vmaf > 0:
                self.append_log(f"🔄 Ejecutando ab-av1 con min-vmaf {current_vmaf}...", "info")
                
                # Procesar con ab-av1 usando el archivo limpio
                cmd_av1 = [
                    "ab-av1", "auto-encode",
                    "-i", cleaned_file,
                    "--preset", str(preset),
                    "--min-vmaf", str(current_vmaf)
                ]
                if self.device_var.get() == "gpu":
                    cmd_av1.append("--gpu")
                    
                self.append_log(f"Ejecutando: {' '.join(cmd_av1)}", "cmd")
                self.update_progress_file(0)  # Reiniciar progreso para nuevo intento
                
                # Ejecutar proceso ab-av1
                process_av1 = subprocess.Popen(
                    cmd_av1, 
                    stdout=subprocess.PIPE, 
                    stderr=subprocess.STDOUT, 
                    text=True,
                    errors='replace'
                )
                
                output_file = None
                final_vmaf = None
                vmaf_values = []
                crf_not_found = False
                encoding_started = False
                
                # Procesar la salida de ab-av1
                for line in iter(process_av1.stdout.readline, ""):
                    if self.stop_processing:
                        process_av1.kill()
                        break
                    
                    line = line.strip()
                    self.append_log(line)
                    
                    # Detección de comienzo de codificación para identificar el VMAF seleccionado
                    if "encoding " in line and ".av1.mkv" in line and not encoding_started:
                        encoding_started = True
                        # El último valor VMAF recolectado antes de este punto es el seleccionado
                        if vmaf_values:
                            selected_crf_vmaf = vmaf_values[-1]
                            self.append_log(f"🎯 VMAF seleccionado para codificación: {selected_crf_vmaf}", "vmaf")
                    
                    # Detección de archivo de salida
                    if ("ab_av1::command::encode" in line and
                        "encoding" in line and
                        ".av1.mkv" in line):
                        match = re.search(r'encoding\s+(.+?\.av1\.mkv)', line)
                        if match:
                            output_path = match.group(1).strip()
                            
                            # Intentar normalizar la codificación
                            try:
                                # Intentar diferentes codificaciones
                                for encoding in ['utf-8', 'latin1', 'cp1252']:
                                    try:
                                        output_path = output_path.encode(encoding).decode('utf-8')
                                        break
                                    except:
                                        continue
                            except:
                                pass
                                
                            if os.path.isabs(output_path):
                                output_file = output_path
                            else:
                                dir_name = os.path.dirname(cleaned_file)
                                output_file = os.path.join(dir_name, output_path)
                            self.append_log(f"Archivo de salida detectado: {output_file}", "info")
                    
                    # Detección VMAF final (existente)
                    if "Final VMAF" in line:
                        match = re.search(r'Final VMAF: ([\d.]+)', line)
                        if match:
                            final_vmaf = match.group(1)
                            self.append_log(f"🎯 VMAF final explícito: {final_vmaf}", "vmaf")
                    
                    # Colección de valores VMAF para crf completo (no sample)
                    if "crf" in line and "VMAF" in line and "sample" not in line:
                        match = re.search(r'crf (\d+) VMAF ([\d.]+)', line)
                        if match:
                            crf = match.group(1)
                            vmaf_value = float(match.group(2))
                            vmaf_values.append(vmaf_value)
                            self.append_log(f"💾 Almacenando VMAF {vmaf_value} para CRF {crf}", "info")
                    
                    # Actualización de progreso basada en los mensajes de fps
                    if "ab_av1::command::encode" in line and "%, " in line and "fps, eta" in line:
                        match = re.search(r'(\d+)%, \d+ fps, eta', line)
                        if match:
                            percentage = int(match.group(1)) / 100.0
                            self.update_progress_file(percentage)
                    
                    # También mantener la detección de progreso anterior como respaldo
                    m = re.search(r'\((\d+)%\)', line)
                    if m:
                        percentage = int(m.group(1)) / 100.0
                        self.update_progress_file(percentage)
                    
                    # Detección de CRF no encontrado
                    if "Failed to find a suitable crf" in line:
                        crf_not_found = True
                
                # Esperar a que termine el proceso
                exit_code_av1 = process_av1.wait()
                
                # Comprobar si el proceso fue exitoso
                if not crf_not_found and exit_code_av1 == 0 and output_file and os.path.exists(output_file):
                    # ¡Éxito! Tenemos un archivo procesado
                    break
                
                # Si falló por CRF no encontrado, preguntar al usuario
                if crf_not_found:
                    user_choice = self.get_vmaf_choice(cleaned_file, current_vmaf)
                    if user_choice == "use_crf":
                        self.append_log("👍 Usuario optó por usar el CRF encontrado", "info")
                        if vmaf_values:
                            final_vmaf = str(vmaf_values[-1])
                        # Aunque no sea el CRF ideal, consideramos el procesamiento como exitoso
                        break
                    elif user_choice == "cancel":
                        self.append_log("⛔ Procesamiento cancelado por el usuario", "warning")
                        if os.path.exists(cleaned_file):
                            os.remove(cleaned_file)
                        return False
                    elif user_choice == "retry":
                        # Reducir VMAF y continuar el bucle con el mismo archivo limpio
                        current_vmaf -= 1
                        self.append_log(f"🔄 Reintentando con min-vmaf {current_vmaf}", "info")
                        continue
                
                # Error general, salir del bucle
                if exit_code_av1 != 0 and not crf_not_found:
                    self.append_log(f"❌ Error al procesar archivo limpio con ab-av1 (código {exit_code_av1})", "error")
                    if os.path.exists(cleaned_file):
                        os.remove(cleaned_file)
                    return False
            
            # Si salimos del bucle sin encontrar un CRF adecuado
            if not output_file or not os.path.exists(output_file):
                self.append_log("❌ No se pudo procesar el archivo con ningún valor VMAF", "error")
                if os.path.exists(cleaned_file):
                    os.remove(cleaned_file)
                return False
            
            # Priorizar el valor de VMAF final en este orden:
            # 1. Mensaje explícito "Final VMAF" (raro)
            # 2. VMAF del CRF seleccionado para codificación completa
            # 3. Promedio de valores VMAF recopilados
            # 4. Valor min-vmaf utilizado
            
            if not final_vmaf and selected_crf_vmaf is not None:
                final_vmaf = str(selected_crf_vmaf)
                self.append_log(f"🎯 Usando VMAF seleccionado como valor final: {final_vmaf}", "vmaf")
            elif not final_vmaf and vmaf_values:
                final_vmaf = str(round(sum(vmaf_values) / len(vmaf_values), 2))
                self.append_log(f"🔄 VMAF final no detectado, usando promedio: {final_vmaf}", "info")
            elif not final_vmaf and current_vmaf > 0:
                final_vmaf = str(current_vmaf)
                self.append_log(f"⚠️ No se detectó ningún VMAF, usando min-vmaf: {final_vmaf}", "warning")
            
            # Renombrar para mantener el nombre original
            original_basename = os.path.basename(file_path)
            original_name, _ = os.path.splitext(original_basename)
            
            output_dir = os.path.dirname(output_file)
            corrected_output = os.path.join(output_dir, f"{original_name}.av1.mkv")
            
            # Renombrar el archivo final
            try:
                if os.path.exists(corrected_output):
                    os.remove(corrected_output)  # Eliminar archivo existente si hay
                shutil.move(output_file, corrected_output)
                self.last_processed_file = corrected_output
                self.append_log(f"Archivo renombrado correctamente: {os.path.basename(corrected_output)}", "success")
            except Exception as e:
                self.append_log(f"No se pudo renombrar archivo: {str(e)}", "warning")
                self.last_processed_file = output_file
            
            # Siempre asignar estos valores antes de salir del método
            self.last_vmaf_value = final_vmaf
            self.last_preset_value = preset
            self.append_log(f"🎯 Valores finales para renombrado: VMAF={final_vmaf}, Preset={preset}", "info")
            
            # Limpiar el archivo temporal
            if os.path.exists(cleaned_file):
                try:
                    os.remove(cleaned_file)
                    self.append_log("🧹 Archivo temporal sin attachments eliminado", "info")
                except Exception as e:
                    self.append_log(f"⚠️ No se pudo eliminar archivo temporal: {str(e)}", "warning")
            
            return True
                
        except Exception as e:
            self.append_log(f"❌ Error en el procesamiento alternativo: {str(e)}", "error")
            if 'cleaned_file' in locals() and cleaned_file and os.path.exists(cleaned_file):
                try:
                    os.remove(cleaned_file)
                except:
                    pass
            return False

    def run_ab_av1_command(self, file_path, preset, initial_vmaf, device):
        cmd = [
            "ab-av1", "auto-encode",
            "-i", file_path,
            "--preset", str(preset),
            "--min-vmaf", str(initial_vmaf)
        ]
        if device.lower() == "gpu":
            cmd.append("--gpu")
        self.append_log(f"Ejecutando: {' '.join(cmd)}", "cmd")
        try:
            process = subprocess.Popen(cmd, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True)
            output, _ = process.communicate()
            return output
        except Exception as e:
            self.append_log(f"Error al ejecutar el comando: {e}", "error")
            return ""

    def extract_vmaf_from_output(self, output):
        match = re.search(r'Final VMAF: ([\d.]+)', output)
        if match:
            return match.group(1)
        return None

    # Añadir esta nueva función para manejar el cierre
    def on_closing(self):
        if self.pending_renames > 0:
            self.exit_requested = True
            mb.showinfo(
                "Tareas pendientes",
                f"Hay {self.pending_renames} renombrado(s) pendiente(s).\n"
                f"El programa se cerrará automáticamente cuando finalicen."
            )
            
            # Desactiva el botón de cierre y cambia el título para indicar estado
            self.title(f"AB-AV1 GUI - Esperando {self.pending_renames} renombrado(s) pendiente(s)...")
            
            # Programa una verificación periódica
            self.check_pending_tasks()
        else:
            # No hay tareas pendientes, cierra normalmente
            self.destroy()
            
    def check_pending_tasks(self):
        if self.pending_renames <= 0:
            self.destroy()  # Cierra la aplicación si no hay tareas pendientes
        else:
            # Verifica cada segundo
            self.after(1000, self.check_pending_tasks)

    def preprocess_file_name(self, file_path):
        """
        Crea una copia del archivo reemplazando « por [ y » por ]
        y mantiene el resto del nombre intacto
        """
        original_dir = os.path.dirname(file_path)
        original_name = os.path.basename(file_path)
        
        # Reemplazar ÚNICAMENTE las comillas angulares por corchetes
        simplified_name = original_name.replace('«', '[').replace('»', ']')
        
        # Verificar si el nombre cambió
        if simplified_name == original_name:
            return file_path  # No es necesario crear copia
        
        # Crear la ruta para el archivo con nombre modificado
        preprocessed_file = os.path.join(original_dir, simplified_name)
        
        # Copiar el archivo
        self.append_log(f"Preparando archivo para procesamiento...", "info")
        shutil.copy2(file_path, preprocessed_file)
        self.append_log(f"Archivo copiado como: {simplified_name}", "success")
        
        # Almacenar la relación entre el archivo original y el simplificado
        self.file_mapping = {
            'original_path': file_path,
            'original_name': original_name,
            'simplified_path': preprocessed_file,
            'simplified_name': simplified_name
        }
        
        return preprocessed_file

if __name__ == "__main__":
    app = AV1EncoderApp()
    app.mainloop()
