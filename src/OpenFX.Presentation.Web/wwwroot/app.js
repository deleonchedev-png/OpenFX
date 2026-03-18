const state = {
  songs: [],
  services: [],
  bibles: [],
  verses: [],
  media: [],
  projectionSettings: null,
  projectionPresets: [],
  serviceDraft: {
    id: null,
    name: "",
    themePresetName: "",
    items: []
  }
};

async function fetchJson(url, options) {
  const response = await fetch(url, {
    headers: { "Content-Type": "application/json" },
    ...options
  });

  if (!response.ok) {
    const errorText = await response.text();
    throw new Error(errorText || `Request failed for ${url}`);
  }

  const contentType = response.headers.get("content-type") ?? "";
  return contentType.includes("application/json") ? response.json() : null;
}

function $(selector) {
  return document.querySelector(selector);
}

function fileUrl(path) {
  return `/api/files?path=${encodeURIComponent(path)}`;
}

function hasProjectionDraft() {
  return [
    $("#projection-title").value.trim(),
    $("#projection-body").value.trim(),
    $("#projection-footer").value.trim()
  ].some(Boolean);
}

function hasServiceItemDraft() {
  return [
    $("#service-item-title").value.trim(),
    $("#service-item-content").value.trim(),
    $("#service-item-notes").value.trim(),
    $("#service-item-file-path").value.trim(),
    $("#service-item-edit-index").value.trim()
  ].some(Boolean);
}

function hasMediaDraft() {
  return [
    $("#media-id").value.trim(),
    $("#media-name").value.trim(),
    $("#media-file-path").value.trim()
  ].some(Boolean);
}

function syncActionStates() {
  $("#song-delete").disabled = !$("#song-id").value;
  $("#service-delete").disabled = !state.serviceDraft.id;
  $("#service-item-clear").disabled = !hasServiceItemDraft();
  $("#preview-send").disabled = !hasProjectionDraft();
  $("#live-send").disabled = !hasProjectionDraft();
  $("#bible-search-button").disabled = !$("#bible-select").value || !$("#bible-search").value.trim();
  $("#bible-reference-button").disabled = !$("#bible-select").value || !$("#bible-reference").value.trim();
  $("#media-delete").disabled = !$("#media-id").value;
  $("#media-new").disabled = !hasMediaDraft();
  $("#projection-settings-reset").disabled = !state.projectionSettings;
}

function setStatus(message, isError = false) {
  const node = $("#projection-status");
  node.textContent = message;
  node.classList.toggle("error", isError);
}

function isValidColor(value) {
  return /^#(?:[0-9a-fA-F]{6}|[0-9a-fA-F]{8})$/.test(value.trim());
}

function toCssColor(value) {
  const normalized = value.trim();
  if (!isValidColor(normalized)) {
    return "";
  }

  if (normalized.length === 7) {
    return normalized;
  }

  const alpha = Number.parseInt(normalized.slice(1, 3), 16) / 255;
  const red = Number.parseInt(normalized.slice(3, 5), 16);
  const green = Number.parseInt(normalized.slice(5, 7), 16);
  const blue = Number.parseInt(normalized.slice(7, 9), 16);
  return `rgba(${red}, ${green}, ${blue}, ${alpha.toFixed(3)})`;
}

function updateColorPreview(inputSelector, previewSelector, statusSelector) {
  const rawValue = $(inputSelector).value.trim();
  const preview = $(previewSelector);
  const status = $(statusSelector);

  if (!rawValue) {
    preview.style.background = "transparent";
    status.textContent = "Usa formato #RRGGBB o #AARRGGBB";
    status.classList.remove("error");
    return false;
  }

  if (!isValidColor(rawValue)) {
    preview.style.background = "transparent";
    status.textContent = "Color no valido.";
    status.classList.add("error");
    return false;
  }

  preview.style.background = toCssColor(rawValue);
  status.textContent = rawValue.toUpperCase();
  status.classList.remove("error");
  return true;
}

function updateVideoPathStatus() {
  const value = $("#settings-background-video").value.trim();
  const status = $("#settings-background-video-status");

  if (!value) {
    status.textContent = "Puedes dejarlo vacío si no usarás video.";
    status.classList.remove("error");
    return true;
  }

  status.textContent = "La ruta se validará al guardar en el servidor.";
  status.classList.remove("error");
  return true;
}

function refreshSettingsValidation() {
  const colorsAreValid = [
    updateColorPreview("#settings-foreground-color", "#settings-foreground-preview", "#settings-foreground-status"),
    updateColorPreview("#settings-accent-color", "#settings-accent-preview", "#settings-accent-status"),
    updateColorPreview("#settings-background-color", "#settings-background-preview", "#settings-background-status")
  ].every(Boolean);

  return updateVideoPathStatus() && colorsAreValid;
}

function resetSongForm() {
  $("#song-id").value = "";
  $("#song-title").value = "";
  $("#song-author").value = "";
  $("#song-lyrics").value = "";
  syncActionStates();
}

function resetMediaForm() {
  $("#media-id").value = "";
  $("#media-name").value = "";
  $("#media-type").value = "Image";
  $("#media-file-path").value = "";
  syncActionStates();
}

function fillMediaForm(asset) {
  $("#media-id").value = asset.id;
  $("#media-name").value = asset.name;
  $("#media-type").value = asset.assetType;
  $("#media-file-path").value = asset.filePath;
  syncActionStates();
}

function fillSongForm(song) {
  $("#song-id").value = song.id;
  $("#song-title").value = song.title;
  $("#song-author").value = song.author;
  $("#song-lyrics").value = sectionsToLyrics(song.sections);
  syncActionStates();
}

function lyricsToSections(rawLyrics) {
  return rawLyrics
    .split(/\r?\n\r?\n/)
    .map(block => block.trim())
    .filter(Boolean)
    .map((block, index) => {
      const lines = block.split(/\r?\n/).filter(Boolean);
      return {
        label: lines.length > 1 ? lines[0] : `Sección ${index + 1}`,
        sortOrder: index + 1,
        content: lines.length > 1 ? lines.slice(1).join("\n") : lines[0] ?? ""
      };
    });
}

function sectionsToLyrics(sections) {
  return sections
    .slice()
    .sort((a, b) => a.sortOrder - b.sortOrder)
    .map(section => `${section.label}\n${section.content}`.trim())
    .join("\n\n");
}

function toSongPayload() {
  return {
    id: $("#song-id").value || null,
    title: $("#song-title").value.trim(),
    author: $("#song-author").value.trim(),
    sections: lyricsToSections($("#song-lyrics").value)
  };
}

function createEmptyServiceDraft() {
  return {
    id: null,
    name: "",
    themePresetName: "",
    items: []
  };
}

function syncServiceForm() {
  $("#service-id").value = state.serviceDraft.id ?? "";
  $("#service-name").value = state.serviceDraft.name;
  $("#service-theme").value = state.serviceDraft.themePresetName ?? "";
  renderServiceEditorItems();
  syncActionStates();
}

function resetServiceForm() {
  state.serviceDraft = createEmptyServiceDraft();
  syncServiceForm();
  resetServiceItemForm();
}

function loadServiceIntoDraft(service) {
  state.serviceDraft = {
    id: service.id,
    name: service.name,
    themePresetName: service.themePresetName ?? "",
    items: service.items
      .slice()
      .sort((a, b) => a.sortOrder - b.sortOrder)
      .map(item => ({ ...item }))
  };
  syncServiceForm();
  resetServiceItemForm();
}

function resetServiceItemForm() {
  $("#service-item-edit-index").value = "";
  $("#service-item-type").value = "Song";
  $("#service-item-title").value = "";
  $("#service-item-content").value = "";
  $("#service-item-notes").value = "";
  $("#service-item-file-path").value = "";
  syncActionStates();
}

function fillServiceItemForm(item, index) {
  $("#service-item-edit-index").value = String(index);
  $("#service-item-type").value = item.itemType;
  $("#service-item-title").value = item.title;
  $("#service-item-content").value = item.content;
  $("#service-item-notes").value = item.notes;
  $("#service-item-file-path").value = item.filePath ?? "";
  syncActionStates();
}

function currentServicePayload() {
  return {
    id: state.serviceDraft.id,
    name: $("#service-name").value.trim(),
    createdAt: null,
    themePresetName: $("#service-theme").value.trim() || null,
    items: state.serviceDraft.items.map((item, index) => ({
      id: item.id ?? null,
      sortOrder: index + 1,
      itemType: item.itemType,
      title: item.title,
      content: item.content,
      notes: item.notes,
      themePresetName: item.themePresetName ?? null,
      filePath: item.filePath ?? null
    }))
  };
}

function currentServiceItemPayload() {
  return {
    id: null,
    itemType: $("#service-item-type").value,
    title: $("#service-item-title").value.trim(),
    content: $("#service-item-content").value.trim(),
    notes: $("#service-item-notes").value.trim(),
    themePresetName: null,
    filePath: $("#service-item-file-path").value.trim() || null
  };
}

function normalizeDraftSortOrder() {
  state.serviceDraft.items = state.serviceDraft.items.map((item, index) => ({
    ...item,
    sortOrder: index + 1
  }));
}

function moveDraftItem(fromIndex, toIndex) {
  if (toIndex < 0 || toIndex >= state.serviceDraft.items.length) {
    return;
  }

  const [item] = state.serviceDraft.items.splice(fromIndex, 1);
  state.serviceDraft.items.splice(toIndex, 0, item);
  normalizeDraftSortOrder();
  renderServiceEditorItems();
}

function fillProjectionSettingsForm(settings) {
  $("#settings-font-family").value = settings.fontFamily;
  $("#settings-text-alignment").value = settings.textAlignment;
  $("#settings-title-size").value = settings.titleFontSize;
  $("#settings-body-size").value = settings.bodyFontSize;
  $("#settings-footer-size").value = settings.footerFontSize;
  $("#settings-overlay-opacity").value = settings.overlayOpacity;
  $("#settings-content-padding").value = settings.contentPadding;
  $("#settings-foreground-color").value = settings.foregroundColor;
  $("#settings-accent-color").value = settings.accentColor;
  $("#settings-background-color").value = settings.backgroundColor;
  $("#settings-background-video").value = settings.backgroundVideoPath || "";
  $("#settings-background-loop").value = settings.backgroundVideoLoop ? "true" : "false";
  refreshSettingsValidation();
}

function currentProjectionSettingsPayload() {
  return {
    fontFamily: $("#settings-font-family").value.trim(),
    textAlignment: $("#settings-text-alignment").value,
    titleFontSize: Number($("#settings-title-size").value || 0),
    bodyFontSize: Number($("#settings-body-size").value || 0),
    footerFontSize: Number($("#settings-footer-size").value || 0),
    overlayOpacity: Number($("#settings-overlay-opacity").value || 0),
    contentPadding: Number($("#settings-content-padding").value || 0),
    foregroundColor: $("#settings-foreground-color").value.trim(),
    accentColor: $("#settings-accent-color").value.trim(),
    backgroundColor: $("#settings-background-color").value.trim(),
    backgroundVideoPath: $("#settings-background-video").value.trim(),
    backgroundVideoLoop: $("#settings-background-loop").value === "true"
  };
}

function currentMediaPayload() {
  return {
    id: $("#media-id").value || null,
    name: $("#media-name").value.trim(),
    filePath: $("#media-file-path").value.trim(),
    assetType: $("#media-type").value
  };
}

function renderStats(dashboard) {
  const target = $("#stats-grid");
  target.innerHTML = "";
  [
    ["Canciones", dashboard.songs],
    ["Servicios", dashboard.services],
    ["Biblias", dashboard.bibles],
    ["Imágenes", dashboard.images],
    ["Videos", dashboard.videos],
    ["Presets", dashboard.themePresets]
  ].forEach(([label, value]) => {
    const card = document.createElement("article");
    card.className = "stat-card";
    card.innerHTML = `<span>${label}</span><strong>${value}</strong>`;
    target.append(card);
  });

  const moduleList = $("#module-list");
  moduleList.innerHTML = "";
  dashboard.availableModules.forEach(module => {
    const item = document.createElement("li");
    item.textContent = module;
    moduleList.append(item);
  });
}

function renderSongs() {
  const target = $("#song-list");
  target.innerHTML = "";

  if (state.songs.length === 0) {
    target.innerHTML = '<div class="empty-state">No hay canciones para mostrar.</div>';
    return;
  }

  state.songs.forEach(song => {
    const card = document.createElement("article");
    card.className = "item-card";
    card.innerHTML = `
      <h4>${song.title}</h4>
      <p class="meta">${song.author || "Autor sin definir"} · ${song.sections.length} secciones</p>
      <div class="inline-actions">
        <button class="button ghost" type="button" data-song-edit="${song.id}">Editar</button>
        <button class="button ghost" type="button" data-song-to-service="${song.id}">Agregar al servicio</button>
        <button class="button ghost" type="button" data-song-preview="${song.id}">Preview</button>
        <button class="button ghost" type="button" data-song-live="${song.id}">Live</button>
      </div>
    `;
    target.append(card);
  });
}

function renderServices() {
  const target = $("#service-list");
  target.innerHTML = "";

  if (state.services.length === 0) {
    target.innerHTML = '<div class="empty-state">No hay servicios guardados.</div>';
    return;
  }

  state.services.forEach(service => {
    const card = document.createElement("article");
    card.className = "item-card";

    const itemsMarkup = service.items.length === 0
      ? '<p class="meta">Sin elementos.</p>'
      : service.items
          .slice()
          .sort((a, b) => a.sortOrder - b.sortOrder)
          .map(item => `
            <div class="service-item-row">
              <div>
                <strong>${item.sortOrder}. ${item.title}</strong>
                <p class="meta">${item.itemType} · ${item.notes || "Sin notas"}</p>
              </div>
              <div class="inline-actions">
                <button class="button ghost" type="button" data-service-preview="${service.id}" data-item-id="${item.id}">Preview</button>
                <button class="button ghost" type="button" data-service-live="${service.id}" data-item-id="${item.id}">Live</button>
              </div>
            </div>
          `)
          .join("");

    card.innerHTML = `
      <h4>${service.name}</h4>
      <p class="meta">${new Date(service.createdAt).toLocaleString()} · ${service.items.length} ítems</p>
      <div class="inline-actions">
        <button class="button ghost" type="button" data-service-edit="${service.id}">Editar servicio</button>
      </div>
      <div class="service-items">${itemsMarkup}</div>
    `;

    target.append(card);
  });
}

function renderServiceEditorItems() {
  const target = $("#service-editor-items");
  target.innerHTML = "";

  if (state.serviceDraft.items.length === 0) {
    target.innerHTML = '<div class="empty-state">Todavía no hay ítems en el borrador del servicio.</div>';
    return;
  }

  state.serviceDraft.items.forEach((item, index) => {
    const card = document.createElement("article");
    card.className = "item-card";
    const mediaTag = item.filePath ? `<span class="media-preview-tag">${item.filePath.split(/[\\\\/]/).pop()}</span>` : "";
    const moveUpDisabled = index === 0 ? "disabled" : "";
    const moveDownDisabled = index === state.serviceDraft.items.length - 1 ? "disabled" : "";
    card.innerHTML = `
      <h4>${index + 1}. ${item.title}</h4>
      <p class="meta">${item.itemType} · ${item.notes || "Sin notas"}</p>
      ${mediaTag}
      <div class="inline-actions">
        <button class="button ghost" type="button" data-draft-item-up="${index}" ${moveUpDisabled}>Subir</button>
        <button class="button ghost" type="button" data-draft-item-down="${index}" ${moveDownDisabled}>Bajar</button>
        <button class="button ghost" type="button" data-draft-item-edit="${index}">Editar</button>
        <button class="button ghost" type="button" data-draft-item-remove="${index}">Eliminar</button>
        <button class="button ghost" type="button" data-draft-item-preview="${index}">Preview</button>
        <button class="button ghost" type="button" data-draft-item-live="${index}">Live</button>
      </div>
    `;
    target.append(card);
  });
}

function renderProjectionSettings(settings) {
  state.projectionSettings = settings;
  const target = $("#projection-settings");
  target.innerHTML = "";
  [
    ["Fuente", settings.fontFamily],
    ["Alineación", settings.textAlignment],
    ["Título", settings.titleFontSize],
    ["Cuerpo", settings.bodyFontSize],
    ["Pie", settings.footerFontSize],
    ["Overlay", settings.overlayOpacity],
    ["Foreground", settings.foregroundColor],
    ["Accent", settings.accentColor],
    ["Background", settings.backgroundColor],
    ["Video fondo", settings.backgroundVideoPath || "Sin asignar"]
  ].forEach(([label, value]) => {
    const dt = document.createElement("dt");
    dt.textContent = label;
    const dd = document.createElement("dd");
    dd.textContent = String(value);
    target.append(dt, dd);
  });
}

function renderBibles() {
  const select = $("#bible-select");
  select.innerHTML = "";

  if (state.bibles.length === 0) {
    const option = document.createElement("option");
    option.textContent = "Sin biblias";
    option.value = "";
    select.append(option);
    syncActionStates();
    return;
  }

  state.bibles.forEach(bible => {
    const option = document.createElement("option");
    option.value = bible.id;
    option.textContent = bible.name;
    select.append(option);
  });

  syncActionStates();
}

function renderVerses() {
  const target = $("#verse-list");
  target.innerHTML = "";

  if (state.verses.length === 0) {
    target.innerHTML = '<div class="empty-state">Busca una palabra para cargar versículos.</div>';
    syncActionStates();
    return;
  }

  state.verses.forEach(verse => {
    const card = document.createElement("article");
    card.className = "item-card";
    card.innerHTML = `
      <h4>${verse.reference}</h4>
      <p class="meta">${verse.text}</p>
      <div class="inline-actions">
        <button class="button ghost" type="button" data-verse-to-service="${verse.id}">Agregar al servicio</button>
        <button class="button ghost" type="button" data-verse-preview="${verse.id}">Preview</button>
        <button class="button ghost" type="button" data-verse-live="${verse.id}">Live</button>
      </div>
    `;
    target.append(card);
  });

  syncActionStates();
}

function renderMedia() {
  const target = $("#media-list");
  target.innerHTML = "";

  if (state.media.length === 0) {
    target.innerHTML = '<div class="empty-state">No hay media registrada todavía.</div>';
    return;
  }

  state.media.forEach(asset => {
    const card = document.createElement("article");
    card.className = "item-card";
    card.innerHTML = `
      <h4>${asset.name}</h4>
      <p class="meta">${asset.assetType} · ${asset.filePath}</p>
      <div class="inline-actions">
        <button class="button ghost" type="button" data-media-edit="${asset.id}">Editar</button>
        <button class="button ghost" type="button" data-media-to-service="${asset.id}">Agregar al servicio</button>
        <button class="button ghost" type="button" data-media-preview="${asset.id}">Preview</button>
        <button class="button ghost" type="button" data-media-live="${asset.id}">Live</button>
      </div>
    `;
    target.append(card);
  });
}

function renderProjectionPresets() {
  const target = $("#projection-preset-list");
  target.innerHTML = "";

  if (state.projectionPresets.length === 0) {
    target.innerHTML = '<div class="empty-state">Todavía no hay presets guardados.</div>';
    return;
  }

  state.projectionPresets.forEach(preset => {
    const card = document.createElement("article");
    card.className = "item-card";
    card.innerHTML = `
      <h4>${preset.name}</h4>
      <p class="meta">${preset.settings.fontFamily} · ${preset.settings.textAlignment} · body ${preset.settings.bodyFontSize}</p>
      <div class="inline-actions">
        <button class="button ghost" type="button" data-preset-apply="${preset.name}">Aplicar</button>
      </div>
    `;
    target.append(card);
  });
}

function updateProjectionState(targetPrefix, content) {
  $(`#${targetPrefix}-state-title`).textContent = content.title || "Sin contenido";
  $(`#${targetPrefix}-state-body`).textContent = content.body || content.footer || "Sin datos";
}

async function loadSongs(query = "") {
  const url = query ? `/api/songs?query=${encodeURIComponent(query)}` : "/api/songs";
  state.songs = await fetchJson(url);
  renderSongs();
}

async function loadServices() {
  state.services = await fetchJson("/api/services");
  renderServices();
}

async function loadBibles() {
  state.bibles = await fetchJson("/api/bibles");
  renderBibles();
}

async function searchVerses() {
  const bibleId = $("#bible-select").value;
  const query = $("#bible-search").value.trim();
  if (!bibleId || !query) {
    state.verses = [];
    renderVerses();
    return;
  }

  state.verses = await fetchJson(`/api/bibles/${bibleId}/search?q=${encodeURIComponent(query)}`);
  renderVerses();
}

async function searchVerseReference() {
  const bibleId = $("#bible-select").value;
  const reference = $("#bible-reference").value.trim();
  if (!bibleId || !reference) {
    state.verses = [];
    renderVerses();
    return;
  }

  state.verses = await fetchJson(`/api/bibles/${bibleId}/reference?reference=${encodeURIComponent(reference)}`);
  renderVerses();
}

async function loadMedia() {
  state.media = await fetchJson("/api/media");
  renderMedia();
  syncActionStates();
}

async function loadProjectionPresets() {
  state.projectionPresets = await fetchJson("/api/settings/projection/presets");
  renderProjectionPresets();
}

async function loadDashboard() {
  const [dashboard, settings, preview, live] = await Promise.all([
    fetchJson("/api/dashboard"),
    fetchJson("/api/settings/projection"),
    fetchJson("/api/projection/preview"),
    fetchJson("/api/projection/live")
  ]);

  renderStats(dashboard);
  renderProjectionSettings(settings);
  fillProjectionSettingsForm(settings);
  updateProjectionState("preview", preview);
  updateProjectionState("live", live);
  syncActionStates();
}

async function sendProjection(url, payload) {
  await fetchJson(url, {
    method: "POST",
    body: JSON.stringify(payload)
  });
  await loadDashboard();
}

function currentProjectionPayload() {
  return {
    kind: "Text",
    title: $("#projection-title").value,
    body: $("#projection-body").value,
    footer: $("#projection-footer").value,
    mediaPath: null,
    sourceType: "Song"
  };
}

function songToProjection(song) {
  return {
    kind: "Text",
    title: song.title,
    body: song.sections.map(section => section.content).join("\n\n"),
    footer: song.author,
    mediaPath: null,
    sourceType: "Song"
  };
}

function verseToProjection(verse) {
  return {
    kind: "Text",
    title: verse.reference,
    body: verse.text,
    footer: "Biblia",
    mediaPath: null,
    sourceType: "Verse"
  };
}

function mediaToProjection(asset) {
  const kind = asset.assetType === "Image" ? "Image" : asset.assetType === "Video" ? "Video" : "Text";
  return {
    kind,
    title: asset.name,
    body: kind === "Text" ? asset.name : "",
    footer: asset.assetType,
    mediaPath: asset.filePath,
    sourceType: asset.assetType
  };
}

function serviceItemToProjection(item) {
  const kind = item.itemType === "Image" ? "Image" : item.itemType === "Video" ? "Video" : "Text";
  return {
    kind,
    title: item.title,
    body: item.content,
    footer: item.notes,
    mediaPath: item.filePath,
    sourceType: item.itemType
  };
}

function songToServiceItem(song) {
  return {
    id: null,
    itemType: "Song",
    title: song.title,
    content: song.sections.map(section => section.content).join("\n\n"),
    notes: song.author ? `Canción: ${song.author}` : "Canción",
    themePresetName: null,
    filePath: null
  };
}

function verseToServiceItem(verse) {
  return {
    id: null,
    itemType: "Verse",
    title: verse.reference,
    content: verse.text,
    notes: "Versículo",
    themePresetName: null,
    filePath: null
  };
}

function mediaToServiceItem(asset) {
  return {
    id: null,
    itemType: asset.assetType,
    title: asset.name,
    content: asset.assetType === "Image" ? "Imagen" : "Video",
    notes: `Media: ${asset.assetType}`,
    themePresetName: null,
    filePath: asset.filePath
  };
}

async function bootstrap() {
  resetServiceForm();
  resetMediaForm();
  await Promise.all([loadDashboard(), loadSongs(), loadServices(), loadBibles(), loadMedia(), loadProjectionPresets()]);
  renderVerses();
  syncActionStates();

  $("#song-form").addEventListener("submit", async event => {
    event.preventDefault();
    const payload = toSongPayload();
    const songId = payload.id;
    const url = songId ? `/api/songs/${songId}` : "/api/songs";
    const method = songId ? "PUT" : "POST";

    await fetchJson(url, { method, body: JSON.stringify(payload) });
    await loadSongs();
    await loadDashboard();
    resetSongForm();
  });

  $("#song-new").addEventListener("click", resetSongForm);

  $("#song-delete").addEventListener("click", async () => {
    const songId = $("#song-id").value;
    if (!songId) {
      return;
    }

    if (!window.confirm("¿Eliminar esta canción?")) {
      return;
    }

    await fetchJson(`/api/songs/${songId}`, { method: "DELETE" });
    await loadSongs();
    await loadDashboard();
    resetSongForm();
  });

  $("#song-search-button").addEventListener("click", async () => {
    await loadSongs($("#song-search").value.trim());
  });

  $("#bible-search-button").addEventListener("click", searchVerses);
  $("#bible-reference-button").addEventListener("click", searchVerseReference);

  $("#bible-import-form").addEventListener("submit", async event => {
    event.preventDefault();
    await fetchJson("/api/bibles/import", {
      method: "POST",
      body: JSON.stringify({
        filePath: $("#bible-import-path").value.trim(),
        format: $("#bible-import-format").value || null,
        name: $("#bible-import-name").value.trim() || null,
        language: $("#bible-import-language").value.trim() || null
      })
    });

    $("#bible-import-path").value = "";
    $("#bible-import-format").value = "";
    $("#bible-import-name").value = "";
    await loadBibles();
    await loadDashboard();
    setStatus("Biblia importada correctamente.");
  });

  $("#service-form").addEventListener("submit", async event => {
    event.preventDefault();
    const payload = currentServicePayload();
    const serviceId = payload.id;
    const url = serviceId ? `/api/services/${serviceId}` : "/api/services";
    const method = serviceId ? "PUT" : "POST";

    await fetchJson(url, { method, body: JSON.stringify(payload) });
    await loadServices();
    await loadDashboard();

    const saved = state.services.find(service => service.id === serviceId)
      ?? state.services.find(service => service.name === payload.name);
    if (saved) {
      loadServiceIntoDraft(saved);
    } else {
      resetServiceForm();
    }
  });

  $("#service-new").addEventListener("click", resetServiceForm);

  $("#service-delete").addEventListener("click", async () => {
    if (!state.serviceDraft.id) {
      return;
    }

    if (!window.confirm("¿Eliminar este servicio guardado?")) {
      return;
    }

    await fetchJson(`/api/services/${state.serviceDraft.id}`, { method: "DELETE" });
    await loadServices();
    await loadDashboard();
    resetServiceForm();
  });

  $("#media-form").addEventListener("submit", async event => {
    event.preventDefault();
    await fetchJson("/api/media", {
      method: "POST",
      body: JSON.stringify(currentMediaPayload())
    });
    await loadMedia();
    await loadDashboard();
    resetMediaForm();
  });

  $("#media-new").addEventListener("click", resetMediaForm);

  $("#media-delete").addEventListener("click", async () => {
    const mediaId = $("#media-id").value;
    if (!mediaId) {
      return;
    }

    if (!window.confirm("¿Eliminar este recurso multimedia?")) {
      return;
    }

    await fetchJson(`/api/media/${mediaId}`, { method: "DELETE" });
    await loadMedia();
    await loadDashboard();
    resetMediaForm();
  });

  $("#service-item-form").addEventListener("submit", event => {
    event.preventDefault();
    const payload = currentServiceItemPayload();
    const editIndex = $("#service-item-edit-index").value;

    if (editIndex === "") {
      state.serviceDraft.items.push(payload);
    } else {
      state.serviceDraft.items[Number(editIndex)] = {
        ...state.serviceDraft.items[Number(editIndex)],
        ...payload
      };
    }

    normalizeDraftSortOrder();
    renderServiceEditorItems();
    resetServiceItemForm();
  });

  $("#service-item-clear").addEventListener("click", resetServiceItemForm);

  $("#preview-send").addEventListener("click", async () => {
    await sendProjection("/api/projection/preview", currentProjectionPayload());
  });

  $("#live-send").addEventListener("click", async () => {
    await sendProjection("/api/projection/live", currentProjectionPayload());
  });

  $("#blackout-send").addEventListener("click", async () => {
    await fetchJson("/api/projection/blackout", { method: "POST" });
    await loadDashboard();
  });

  $("#projection-settings-form").addEventListener("submit", async event => {
    event.preventDefault();

    if (!refreshSettingsValidation()) {
      setStatus("Corrige los colores antes de guardar.", true);
      return;
    }

    await fetchJson("/api/settings/projection", {
      method: "PUT",
      body: JSON.stringify(currentProjectionSettingsPayload())
    });

    setStatus("Ajustes de proyección guardados.");
    await loadDashboard();
  });

  $("#projection-settings-refresh").addEventListener("click", async () => {
    await loadDashboard();
    setStatus("Ajustes recargados desde el servidor.");
  });

  $("#projection-settings-reset").addEventListener("click", async () => {
    if (!window.confirm("¿Restablecer la configuración de proyección?")) {
      return;
    }

    await fetchJson("/api/settings/projection/reset", { method: "POST" });
    await loadDashboard();
    setStatus("Configuración restablecida.");
  });

  $("#projection-preset-form").addEventListener("submit", async event => {
    event.preventDefault();
    const name = $("#projection-preset-name").value.trim();
    if (!name) {
      setStatus("Escribe un nombre para el preset.", true);
      return;
    }

    if (!refreshSettingsValidation()) {
      setStatus("Corrige los colores antes de guardar el preset.", true);
      return;
    }

    await fetchJson("/api/settings/projection/presets", {
      method: "POST",
      body: JSON.stringify({
        name,
        settings: currentProjectionSettingsPayload()
      })
    });

    $("#projection-preset-name").value = "";
    await loadProjectionPresets();
    await loadDashboard();
    setStatus("Preset guardado.");
  });

  [
    "#song-title",
    "#song-author",
    "#song-lyrics",
    "#service-name",
    "#service-theme",
    "#service-item-title",
    "#service-item-content",
    "#service-item-notes",
    "#service-item-file-path",
    "#media-name",
    "#media-file-path",
    "#media-type",
    "#projection-title",
    "#projection-body",
    "#projection-footer",
    "#bible-search",
    "#bible-reference",
    "#bible-select",
    "#settings-foreground-color",
    "#settings-accent-color",
    "#settings-background-color",
    "#settings-background-video"
  ].forEach(selector => {
    $(selector).addEventListener("input", () => {
      refreshSettingsValidation();
      syncActionStates();
    });
  });

  $("#bible-select").addEventListener("change", syncActionStates);

  document.addEventListener("click", async event => {
    const target = event.target;

    const editSongId = target.dataset.songEdit;
    if (editSongId) {
      const song = state.songs.find(item => item.id === editSongId);
      if (song) {
        fillSongForm(song);
      }
    }

    const addSongToServiceId = target.dataset.songToService;
    if (addSongToServiceId) {
      const song = state.songs.find(item => item.id === addSongToServiceId);
      if (song) {
        state.serviceDraft.items.push(songToServiceItem(song));
        normalizeDraftSortOrder();
        renderServiceEditorItems();
      }
    }

    const previewSongId = target.dataset.songPreview;
    if (previewSongId) {
      const song = state.songs.find(item => item.id === previewSongId);
      if (song) {
        await sendProjection("/api/projection/preview", songToProjection(song));
      }
    }

    const liveSongId = target.dataset.songLive;
    if (liveSongId) {
      const song = state.songs.find(item => item.id === liveSongId);
      if (song) {
        await sendProjection("/api/projection/live", songToProjection(song));
      }
    }

    const verseToServiceId = target.dataset.verseToService;
    if (verseToServiceId) {
      const verse = state.verses.find(item => item.id === verseToServiceId);
      if (verse) {
        state.serviceDraft.items.push(verseToServiceItem(verse));
        normalizeDraftSortOrder();
        renderServiceEditorItems();
      }
    }

    const versePreviewId = target.dataset.versePreview;
    if (versePreviewId) {
      const verse = state.verses.find(item => item.id === versePreviewId);
      if (verse) {
        await sendProjection("/api/projection/preview", verseToProjection(verse));
      }
    }

    const verseLiveId = target.dataset.verseLive;
    if (verseLiveId) {
      const verse = state.verses.find(item => item.id === verseLiveId);
      if (verse) {
        await sendProjection("/api/projection/live", verseToProjection(verse));
      }
    }

    const mediaToServiceId = target.dataset.mediaToService;
    if (mediaToServiceId) {
      const asset = state.media.find(item => item.id === mediaToServiceId);
      if (asset) {
        state.serviceDraft.items.push(mediaToServiceItem(asset));
        normalizeDraftSortOrder();
        renderServiceEditorItems();
      }
    }

    const mediaEditId = target.dataset.mediaEdit;
    if (mediaEditId) {
      const asset = state.media.find(item => item.id === mediaEditId);
      if (asset) {
        fillMediaForm(asset);
      }
    }

    const mediaPreviewId = target.dataset.mediaPreview;
    if (mediaPreviewId) {
      const asset = state.media.find(item => item.id === mediaPreviewId);
      if (asset) {
        await sendProjection("/api/projection/preview", mediaToProjection(asset));
      }
    }

    const mediaLiveId = target.dataset.mediaLive;
    if (mediaLiveId) {
      const asset = state.media.find(item => item.id === mediaLiveId);
      if (asset) {
        await sendProjection("/api/projection/live", mediaToProjection(asset));
      }
    }

    const serviceEditId = target.dataset.serviceEdit;
    if (serviceEditId) {
      const service = state.services.find(item => item.id === serviceEditId);
      if (service) {
        loadServiceIntoDraft(service);
      }
    }

    const previewServiceId = target.dataset.servicePreview;
    if (previewServiceId) {
      const service = state.services.find(item => item.id === previewServiceId);
      const selected = service?.items.find(item => item.id === target.dataset.itemId);
      if (selected) {
        await sendProjection("/api/projection/preview", serviceItemToProjection(selected));
      }
    }

    const liveServiceId = target.dataset.serviceLive;
    if (liveServiceId) {
      const service = state.services.find(item => item.id === liveServiceId);
      const selected = service?.items.find(item => item.id === target.dataset.itemId);
      if (selected) {
        await sendProjection("/api/projection/live", serviceItemToProjection(selected));
      }
    }

    const draftEditIndex = target.dataset.draftItemEdit;
    if (draftEditIndex !== undefined) {
      fillServiceItemForm(state.serviceDraft.items[Number(draftEditIndex)], Number(draftEditIndex));
    }

    const draftMoveUpIndex = target.dataset.draftItemUp;
    if (draftMoveUpIndex !== undefined) {
      moveDraftItem(Number(draftMoveUpIndex), Number(draftMoveUpIndex) - 1);
    }

    const draftMoveDownIndex = target.dataset.draftItemDown;
    if (draftMoveDownIndex !== undefined) {
      moveDraftItem(Number(draftMoveDownIndex), Number(draftMoveDownIndex) + 1);
    }

    const draftRemoveIndex = target.dataset.draftItemRemove;
    if (draftRemoveIndex !== undefined) {
      if (!window.confirm("¿Eliminar este ítem del borrador del servicio?")) {
        return;
      }

      state.serviceDraft.items.splice(Number(draftRemoveIndex), 1);
      normalizeDraftSortOrder();
      renderServiceEditorItems();
      resetServiceItemForm();
    }

    const draftPreviewIndex = target.dataset.draftItemPreview;
    if (draftPreviewIndex !== undefined) {
      await sendProjection("/api/projection/preview", serviceItemToProjection(state.serviceDraft.items[Number(draftPreviewIndex)]));
    }

    const draftLiveIndex = target.dataset.draftItemLive;
    if (draftLiveIndex !== undefined) {
      await sendProjection("/api/projection/live", serviceItemToProjection(state.serviceDraft.items[Number(draftLiveIndex)]));
    }

    const presetApplyName = target.dataset.presetApply;
    if (presetApplyName) {
      await fetchJson(`/api/settings/projection/presets/${encodeURIComponent(presetApplyName)}/apply`, {
        method: "POST"
      });
      await loadDashboard();
      setStatus(`Preset aplicado: ${presetApplyName}.`);
    }
  });
}

bootstrap().catch(error => {
  console.error(error);
  document.body.insertAdjacentHTML("beforeend", `<div class="panel" style="margin: 24px;">${error.message}</div>`);
});
