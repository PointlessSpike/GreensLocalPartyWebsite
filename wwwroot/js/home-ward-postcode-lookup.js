(() => {
    let wardsGeoJsonPromise = null;
    let postcodeMappingsPromise = null;

    function pointInRing(point, ring) {
        const [x, y] = point;
        let inside = false;

        for (let i = 0, j = ring.length - 1; i < ring.length; j = i++) {
            const [xi, yi] = ring[i];
            const [xj, yj] = ring[j];
            const intersects = ((yi > y) !== (yj > y))
                && (x < ((xj - xi) * (y - yi)) / (yj - yi) + xi);

            if (intersects) {
                inside = !inside;
            }
        }

        return inside;
    }

    function polygonContainsPoint(point, polygon) {
        if (!pointInRing(point, polygon[0])) {
            return false;
        }

        return !polygon.slice(1).some(ring => pointInRing(point, ring));
    }

    function geometryContainsPoint(geometry, point) {
        if (!geometry) {
            return false;
        }

        if (geometry.type === 'Polygon') {
            return polygonContainsPoint(point, geometry.coordinates);
        }

        if (geometry.type === 'MultiPolygon') {
            return geometry.coordinates.some(polygon => polygonContainsPoint(point, polygon));
        }

        return false;
    }

    function getWardsGeoJson() {
        if (!wardsGeoJsonPromise) {
            wardsGeoJsonPromise = fetch('/uploads/ward-data/wards.geojson')
                .then(response => {
                    if (!response.ok) {
                        throw new Error('Could not load ward boundaries.');
                    }

                    return response.json();
                });
        }

        return wardsGeoJsonPromise;
    }

    function getPostcodeMappings() {
        if (!postcodeMappingsPromise) {
            postcodeMappingsPromise = fetch('/uploads/ward-data/postcode-ward.csv')
                .then(response => response.ok ? response.text() : null)
                .then(csv => {
                    if (!csv) {
                        return null;
                    }

                    const mappings = new Map();
                    csv.split(/\r?\n/).slice(1).forEach(line => {
                        const [postcode, ward] = line.split(',').map(value => value.trim());
                        if (postcode && ward) {
                            mappings.set(postcode.replace(/\s+/g, '').toUpperCase(), ward);
                        }
                    });
                    return mappings;
                });
        }

        return postcodeMappingsPromise;
    }

    function setResult(resultElement, message, tone) {
        resultElement.textContent = message;
        resultElement.classList.remove('text-danger', 'text-warning', 'text-success', 'text-muted');

        switch (tone) {
            case 'danger':
                resultElement.classList.add('text-danger');
                break;
            case 'warning':
                resultElement.classList.add('text-warning');
                break;
            case 'success':
                resultElement.classList.add('text-success');
                break;
            default:
                resultElement.classList.add('text-muted');
                break;
        }
    }

    async function lookupWard(postcode) {
        const normalizedPostcode = postcode.replace(/\s+/g, '').toUpperCase();
        const localMappings = await getPostcodeMappings();
        const localWard = localMappings?.get(normalizedPostcode);
        if (localWard) {
            return { ward: localWard };
        }

        const postcodeResponse = await fetch(`https://api.postcodes.io/postcodes/${encodeURIComponent(normalizedPostcode)}`);
        const postcodeJson = await postcodeResponse.json();

        if (postcodeJson.status !== 200 || !postcodeJson.result) {
            return { error: 'Postcode not found. Please check and try again.', tone: 'danger' };
        }

        const district = postcodeJson.result.admin_district;
        const latitude = postcodeJson.result.latitude;
        const longitude = postcodeJson.result.longitude;

        if (typeof latitude !== 'number' || typeof longitude !== 'number') {
            return { error: 'This postcode did not return a usable location.', tone: 'danger' };
        }

        const wardsGeoJson = await getWardsGeoJson();
        const matchedFeature = wardsGeoJson.features?.find(feature =>
            geometryContainsPoint(feature.geometry, [longitude, latitude]));

        const properties = matchedFeature?.properties ?? {};
        const ward = properties.ward ?? properties.ward_name ?? properties.name ?? properties.code;
        if (!ward) {
            return { error: 'We could not match that postcode to a ward.', tone: 'warning' };
        }

        return { ward };
    }

    function initializeLookup(container) {
        const postcodeInput = container.querySelector('[data-home-ward-postcode]');
        const lookupButton = container.querySelector('[data-home-ward-lookup-button]');
        const result = container.querySelector('[data-home-ward-lookup-result]');
        const homeWardSelect = container.querySelector('[data-home-ward-select]');

        if (!postcodeInput || !lookupButton || !result || !homeWardSelect) {
            return;
        }

        async function runLookup() {
            const postcode = postcodeInput.value.trim();
            if (!postcode) {
                setResult(result, 'Enter a postcode to fill the Home Ward field automatically.', 'muted');
                return;
            }

            lookupButton.disabled = true;
            setResult(result, 'Looking up ward…', 'muted');

            try {
                const lookupResult = await lookupWard(postcode);
                if (lookupResult.error) {
                    setResult(result, lookupResult.error, lookupResult.tone);
                    return;
                }

                homeWardSelect.value = lookupResult.ward;
                homeWardSelect.dispatchEvent(new Event('change', { bubbles: true }));
                setResult(result, `Home Ward set to ${lookupResult.ward}.`, 'success');
            } catch {
                setResult(result, 'Could not look up postcode. Please try again.', 'danger');
            } finally {
                lookupButton.disabled = false;
            }
        }

        lookupButton.addEventListener('click', runLookup);
        postcodeInput.addEventListener('keydown', event => {
            if (event.key === 'Enter') {
                event.preventDefault();
                runLookup();
            }
        });
    }

    document.addEventListener('DOMContentLoaded', () => {
        document.querySelectorAll('[data-home-ward-lookup]').forEach(initializeLookup);
    });
})();
