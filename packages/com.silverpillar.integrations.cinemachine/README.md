# SilverPillar - Cinemachine Integration

A standalone Unity Package Manager package for Unity 6 and Cinemachine 3.1.8.

## Installation

Extract the package folder into your project's Packages directory, or use
Window > Package Manager > + > Install package from disk and select package.json.

The package declares com.unity.cinemachine as a dependency. Its runtime assembly
references Unity.Cinemachine. No Editor assembly, Odin, Edgar, TopDown Engine
or other SilverPillar package is required for this component.

If another custom assembly needs to access these components, add
SilverPillar.Integrations.Cinemachine to its assembly definition references.

## Ground Plane Confiner

Add the Ground Plane Confiner component to a Cinemachine Camera. Assign an
upright BoxCollider covering the permitted visible XZ rectangle, with its bottom
at floor height. Remove conflicting Cinemachine confiner components.
The collider does not need to encompass the camera itself. Use a trigger if
you do not want the volume to physically block gameplay objects.

Change the active room via SetBounds(BoxCollider), remove confinement with
ClearBounds(), and inspect Status or IsFullyConfined to check the result.

The component supports standard perspective and orthographic cameras, with
optional automatic zoom. It assumes a flat ground plane, rectangular room
bounds, and a symmetric nonphysical camera projection. It does not guarantee
confinement during Cinemachine blends or when the minimum zoom still cannot fit.
