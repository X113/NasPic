(() => {
  const dropZone = document.querySelector("[data-drop-zone]");
  const fileInput = dropZone?.querySelector(".file-input");
  const indicator = dropZone?.querySelector("[data-selected]");

  if (!dropZone || !fileInput || !indicator) {
    return;
  }

  const updateIndicator = (files) => {
    if (!files || files.length === 0) {
      indicator.textContent = "未选择文件";
      return;
    }

    const names = Array.from(files)
      .slice(0, 3)
      .map((file) => file.name);

    const more = files.length > 3 ? ` +${files.length - 3}` : "";
    indicator.textContent = `${names.join(", ")}${more}`;
  };

  fileInput.addEventListener("change", (event) => {
    updateIndicator(event.target.files);
  });

  ["dragenter", "dragover"].forEach((eventName) => {
    dropZone.addEventListener(eventName, (event) => {
      event.preventDefault();
      event.stopPropagation();
      dropZone.classList.add("is-dragging");
    });
  });

  ["dragleave", "drop"].forEach((eventName) => {
    dropZone.addEventListener(eventName, (event) => {
      event.preventDefault();
      event.stopPropagation();

      if (event.type === "drop" && event.dataTransfer?.files?.length) {
        fileInput.files = event.dataTransfer.files;
        updateIndicator(event.dataTransfer.files);
      }

      dropZone.classList.remove("is-dragging");
    });
  });
})();
