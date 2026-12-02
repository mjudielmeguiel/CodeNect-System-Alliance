const maps = new WeakMap();
let leafletPromise;
const defaultView = [14.6, 120.98];

function loadAsset(tag, url, integrity) {
    return new Promise((resolve, reject) => {
        const element = document.createElement(tag);
        element.integrity = integrity;
        element.crossOrigin = "anonymous";
        element.onload = resolve;
        element.onerror = () => {
            element.remove();
            reject(new Error("Leaflet asset failed to load."));
        };
        if (tag === "link") {
            element.rel = "stylesheet";
            element.href = url;
        } else {
            element.src = url;
        }
        document.head.append(element);
    });
}

function loadLeaflet() {
    if (!leafletPromise) {
        const cdn = "https://unpkg.com/leaflet@1.9.4/dist/";
        leafletPromise = Promise.all([
            loadAsset("link", cdn + "leaflet.css", "sha256-p4NxAoJBhIIN+hmNHrzRCf9tD/miZyoHS5obTRR9BMY="),
            loadAsset("script", cdn + "leaflet.js", "sha256-20nQCchB9co0qIjJZRGuk2/Z9VM+kNiyxNV1lvTlZBo=")
        ]).then(() => window.L);
    }
    return leafletPromise;
}

export async function render(element, pins, focusId, editable, latitude, longitude, receiver, tilesUrl, attribution) {
    if (!element?.isConnected) return;
    const leaflet = await loadLeaflet();
    if (!element.isConnected) return;

    let state = maps.get(element);
    if (!state) {
        const map = leaflet.map(element, { scrollWheelZoom: false }).setView(defaultView, 11);
        const markers = leaflet.layerGroup().addTo(map);
        leaflet.tileLayer(tilesUrl || "https://tile.openstreetmap.org/{z}/{x}/{y}.png", {
            maxZoom: 19,
            attribution: attribution || '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap contributors</a>'
        }).addTo(map);
        state = { map, markers, marker: null, coordinates: null, signature: null, focused: undefined };
        maps.set(element, state);
        if (editable) {
            map.on("click", ({ latlng }) => {
                const lat = Math.round(latlng.lat * 1e6) / 1e6;
                const lng = Math.round(latlng.wrap().lng * 1e6) / 1e6;
                setPickerMarker(leaflet, state, lat, lng, false);
                receiver.invokeMethodAsync("SelectCoordinate", lat, lng).catch(error => console.error(error));
            });
        }
    }

    if (editable) {
        setPickerMarker(leaflet, state, latitude, longitude, true);
        return;
    }

    const signature = JSON.stringify(pins);
    if (state.signature === signature && state.focused === focusId) return;
    state.signature = signature;
    state.focused = focusId;
    state.markers.clearLayers();
    let selected;
    for (const pin of pins) {
        const content = document.createElement("div");
        const title = document.createElement("strong");
        title.textContent = pin.name;
        content.append(title);
        if (pin.address) {
            const address = document.createElement("div");
            address.textContent = pin.address;
            content.append(address);
        }
        const link = document.createElement("a");
        link.href = "/branches/edit/" + encodeURIComponent(pin.id);
        link.textContent = "Edit branch location";
        content.append(link);
        const marker = leaflet.marker([pin.latitude, pin.longitude], { title: pin.name, alt: pin.name })
            .addTo(state.markers).bindPopup(content);
        if (pin.id === focusId) selected = marker;
    }

    if (selected) {
        state.map.setView(selected.getLatLng(), 16);
        selected.openPopup();
    } else if (pins.length) {
        state.map.fitBounds(pins.map(pin => [pin.latitude, pin.longitude]), { padding: [36, 36], maxZoom: 16 });
    }
}

function setPickerMarker(leaflet, state, latitude, longitude, pan) {
    if (!Number.isFinite(latitude) || !Number.isFinite(longitude) || Math.abs(latitude) > 90 || Math.abs(longitude) > 180) {
        state.marker?.remove();
        state.marker = null;
        state.coordinates = null;
        return;
    }

    const key = latitude + "," + longitude;
    if (state.coordinates === key) return;
    state.coordinates = key;
    if (state.marker) state.marker.setLatLng([latitude, longitude]);
    else state.marker = leaflet.marker([latitude, longitude], { title: "Branch location" }).addTo(state.map);
    if (pan) state.map.setView([latitude, longitude], Math.max(state.map.getZoom(), 15));
}

export function remove(element) {
    maps.get(element)?.map.remove();
    maps.delete(element);
}