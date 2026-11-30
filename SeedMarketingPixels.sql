-- Sample marketing pixel seed data
-- Execute manually after migration if you want default pixels in the database.

INSERT INTO MarketingPixels (Name, Platform, PixelId, CustomScript, IsActive, CreatedAt)
VALUES
('Meta Main Pixel', 'Meta', '123456789012345', NULL, 0, GETDATE()),
('TikTok Main Pixel', 'TikTok', 'C1234567890ABCDE', NULL, 0, GETDATE());

-- Note:
-- Keep IsActive = 0 until you verify real PixelId values.
-- Pixel IDs and scripts should be updated from the admin panel.
