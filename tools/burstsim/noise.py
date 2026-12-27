"""The tileable detail the bake is too coarse to hold: rounded lumps, as cauliflower is."""
import numpy as np
import torch


def worley(n: int, cells: int, seed: int, dev="cuda") -> torch.Tensor:
    """Distance to the nearest of one jittered point a cell, 0 at a point and about 1 between them; tileable."""
    g = torch.Generator(device=dev).manual_seed(seed)
    pts = torch.rand((cells, cells, cells, 3), device=dev, generator=g)
    a = (torch.arange(n, device=dev) + 0.5) / n * cells
    x, y, z = torch.meshgrid(a, a, a, indexing="ij")
    base = torch.stack((x, y, z), -1)
    ic = base.floor().long()
    best = torch.full((n, n, n), 9.0, device=dev)
    for di in (-1, 0, 1):
        for dj in (-1, 0, 1):
            for dk in (-1, 0, 1):
                c = ic + torch.tensor((di, dj, dk), device=dev)
                w = c % cells
                q = pts[w[..., 0], w[..., 1], w[..., 2]] + c - base
                best = torch.minimum(best, (q * q).sum(-1))
    return best.sqrt().clamp(max=1.0)


def detail(n: int = 128) -> np.ndarray:
    """Three sizes of lump, the small ones riding on the large."""
    f = 0.58 * worley(n, 6, 3) + 0.28 * worley(n, 13, 5) + 0.14 * worley(n, 27, 9)
    f = (f - f.min()) / (f.max() - f.min())
    return f.cpu().numpy().astype(np.float32)
