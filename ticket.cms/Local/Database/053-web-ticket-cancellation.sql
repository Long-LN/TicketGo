USE ticket_local;
-- Local customer requests and manual CMS decisions. All ticket state changes share the Gate/revocation mutex.
CREATE TABLE LocalWebCancellationRequests (
    OrderId CHAR(36) CHARACTER SET ascii PRIMARY KEY,
    Reason VARCHAR(1000) NOT NULL,
    State VARCHAR(12) NOT NULL DEFAULT 'REQUESTED',
    Amount BIGINT NOT NULL,
    RequestedAtUtc DATETIME(6) NOT NULL,
    DecidedAtUtc DATETIME(6) NULL,
    DecidedBy INT NULL,
    DecisionNote VARCHAR(255) NULL,
    RefundedAtUtc DATETIME(6) NULL,
    RefundedBy INT NULL,
    RefundReference VARCHAR(100) NULL,
    CHECK (State IN ('REQUESTED', 'APPROVED', 'REJECTED', 'REFUNDED')),
    CHECK (Amount >= 0),
    FOREIGN KEY (OrderId) REFERENCES LocalWebOrders(OrderId)
) ENGINE=InnoDB;

DELIMITER $$
CREATE FUNCTION LocalWeb_CancellationEligibility(orderKey CHAR(36), orderState VARCHAR(24), startTime DATETIME)
RETURNS VARCHAR(20) NOT DETERMINISTIC READS SQL DATA
BEGIN
    IF orderState <> 'CONFIRMED_LOCAL' THEN RETURN 'NOT_CONFIRMED'; END IF;
    IF EXISTS (SELECT 1 FROM LocalWebTickets WHERE OrderId=orderKey AND CheckInAtUtc IS NOT NULL) THEN
        RETURN 'USED';
    END IF;
    IF NOT EXISTS (SELECT 1 FROM LocalWebOrderSeats WHERE OrderId=orderKey) OR EXISTS (
        SELECT 1 FROM LocalWebOrderSeats os LEFT JOIN LocalWebTickets t ON t.OrderId=os.OrderId AND t.SeatId=os.SeatId
        WHERE os.OrderId=orderKey AND (t.TicketId IS NULL OR t.Status<>'ACTIVE')
    ) THEN RETURN 'INACTIVE'; END IF;
    IF LocalWeb_UtcNow() > TIMESTAMPADD(HOUR, -7, TIMESTAMPADD(DAY, -7, startTime)) THEN
        RETURN 'DEADLINE';
    END IF;
    RETURN 'ELIGIBLE';
END$$

DROP FUNCTION LocalWeb_OrderJson$$
CREATE FUNCTION LocalWeb_OrderJson(orderKey CHAR(36),withQR BOOLEAN) RETURNS JSON READS SQL DATA
BEGIN
    RETURN (SELECT JSON_OBJECT('OrderId',o.OrderId,'HoldId',o.HoldId,'ScheduleId',o.ScheduleId,'Status',o.Status,'Source',o.Source,
        'Revision',o.Revision,'CustomerName',o.CustomerName,'TotalAmount',o.TotalAmount,'SubtotalAmount',o.SubtotalAmount,'DiscountAmount',o.DiscountAmount,'VoucherCode',o.VoucherCode,
        'ShowName',s.ShowName,'HallName',s.HallName,'VenueName',s.VenueName,'ScheduleTime',DATE_FORMAT(s.StartTime,'%Y-%m-%dT%H:%i:%s+07:00'),
        'CreatedAtUtc',DATE_FORMAT(o.CreatedAtUtc,'%Y-%m-%dT%H:%i:%s.%fZ'),'ExpiresAtUtc',DATE_FORMAT(o.ExpiresAtUtc,'%Y-%m-%dT%H:%i:%s.%fZ'),
        'ConfirmedAtUtc',DATE_FORMAT(o.ConfirmedAtUtc,'%Y-%m-%dT%H:%i:%s.%fZ'),'ReferenceCode',o.ReferenceCode,
        'ServerUtc',DATE_FORMAT(LocalWeb_UtcNow(),'%Y-%m-%dT%H:%i:%s.%fZ'),'CancellationState',r.State,
        'CancellationDeadline',IF(o.Status='CONFIRMED_LOCAL',DATE_FORMAT(TIMESTAMPADD(DAY,-7,s.StartTime),'%Y-%m-%dT%H:%i:%s+07:00'),NULL),
        'CancellationEligibility',IF(withQR AND r.OrderId IS NULL,LocalWeb_CancellationEligibility(o.OrderId,o.Status,s.StartTime),NULL),
        'Seats',COALESCE((SELECT JSON_ARRAYAGG(JSON_OBJECT('SeatId',os.SeatId,'SeatName',os.SeatName,'Price',os.Price,
            'SeatTypeName',st.SeatTypeName,'TicketId',t.TicketId,'TicketCode',t.TicketCode,
            'QRCode',IF(withQR,t.QRCode,NULL),'TicketStatus',t.Status,'CheckInAtUtc',DATE_FORMAT(t.CheckInAtUtc,'%Y-%m-%dT%H:%i:%s.%fZ')))
            FROM LocalWebOrderSeats os
            JOIN LocalScheduleSeatSnapshots ss ON ss.ScheduleId=os.ScheduleId AND ss.SeatId=os.SeatId
            LEFT JOIN LocalScheduleTypeSnapshots st ON st.ScheduleId=ss.ScheduleId AND st.HallSeatTypeId=ss.HallSeatTypeId
            LEFT JOIN LocalWebTickets t ON t.OrderId=os.OrderId AND t.SeatId=os.SeatId WHERE os.OrderId=o.OrderId),JSON_ARRAY()))
        FROM LocalWebOrders o JOIN LocalScheduleRows s ON s.ScheduleId=o.ScheduleId
        LEFT JOIN LocalWebCancellationRequests r ON r.OrderId=o.OrderId WHERE o.OrderId=orderKey);
END$$

DROP PROCEDURE LocalWeb_Order_GetOwnOrder$$
CREATE PROCEDURE LocalWeb_Order_GetOwnOrder(IN p_UserId INT,IN p_SessionId CHAR(36),IN p_OrderId CHAR(36),
    OUT p_HttpStatus INT,OUT p_ResponseCode INT,OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    SET p_HttpStatus=401,p_ResponseCode=-8102,p_ResponseMessage='Phiên đăng nhập không hợp lệ.';
    IF NOT EXISTS(SELECT 1 FROM LocalCustomerSessions cs JOIN LocalCustomers c ON c.UserId=cs.UserId
        WHERE cs.UserId=p_UserId AND cs.SessionId=p_SessionId AND cs.RevokedAt IS NULL AND cs.ExpiresAt>LocalWeb_UtcNow()
        AND c.UserStatus=1 AND NOT c.IsDeleted) THEN LEAVE main; END IF;
    CALL LocalWeb_Booking_ExpireHolds(100);
    IF NOT EXISTS(SELECT 1 FROM LocalWebOrders WHERE OrderId=p_OrderId AND UserId=p_UserId) THEN
        SET p_HttpStatus=404,p_ResponseCode=-404,p_ResponseMessage='Không tìm thấy đơn vé.';
        LEAVE main;
    END IF;
    SET p_HttpStatus=200,p_ResponseCode=1,p_ResponseMessage='Success';
    SELECT JSON_SET(LocalWeb_OrderJson(o.OrderId,TRUE),'$.CustomerPhone',o.Phone,'$.CustomerEmail',o.Email,
        '$.VenueAddress',s.VenueAddr,'$.CancellationDecisionNote',r.DecisionNote) AS ResultJson
    FROM LocalWebOrders o JOIN LocalScheduleRows s ON s.ScheduleId=o.ScheduleId
    LEFT JOIN LocalWebCancellationRequests r ON r.OrderId=o.OrderId WHERE o.OrderId=p_OrderId;
END$$

CREATE PROCEDURE LocalWeb_Cancellation_GetOwnOrders(IN p_UserId INT, IN p_SessionId CHAR(36), IN p_Page INT, IN p_Filter VARCHAR(10),
    OUT p_HttpStatus INT, OUT p_ResponseCode INT, OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE pageOffset INT;
    DECLARE allCount INT;
    DECLARE successCount INT;
    DECLARE pendingCount INT;
    SET p_HttpStatus=401,p_ResponseCode=-8102,p_ResponseMessage='Phiên đăng nhập không hợp lệ.';
    IF NOT EXISTS(SELECT 1 FROM LocalCustomerSessions cs JOIN LocalCustomers c ON c.UserId=cs.UserId
        WHERE cs.UserId=p_UserId AND cs.SessionId=p_SessionId AND cs.RevokedAt IS NULL AND cs.ExpiresAt>LocalWeb_UtcNow()
        AND c.UserStatus=1 AND NOT c.IsDeleted) THEN LEAVE main; END IF;
    SET p_HttpStatus=400,p_ResponseCode=-600,p_ResponseMessage='Bộ lọc hoặc số trang không hợp lệ.';
    IF p_Page IS NULL OR p_Page NOT BETWEEN 1 AND 100000 OR p_Filter IS NULL OR p_Filter NOT IN ('all','success','pending') THEN
        LEAVE main;
    END IF;
    CALL LocalWeb_Booking_ExpireHolds(100);
    SET pageOffset=(p_Page-1)*20;
    SELECT COUNT(*),COALESCE(SUM(o.Status='CONFIRMED_LOCAL' AND (r.State IS NULL OR r.State='REJECTED')),0),
        COALESCE(SUM(r.State IN ('REQUESTED','APPROVED')),0) INTO allCount,successCount,pendingCount
    FROM LocalWebOrders o LEFT JOIN LocalWebCancellationRequests r ON r.OrderId=o.OrderId WHERE o.UserId=p_UserId;
    SET p_HttpStatus=200,p_ResponseCode=1,p_ResponseMessage='Success';
    SELECT JSON_OBJECT('Total',CASE p_Filter WHEN 'success' THEN successCount WHEN 'pending' THEN pendingCount ELSE allCount END,
        'AllCount',allCount,'SuccessCount',successCount,'PendingCount',pendingCount,'Page',p_Page,
        'Items',COALESCE(JSON_ARRAYAGG(LocalWeb_OrderJson(filtered.OrderId,FALSE)),JSON_ARRAY())) AS ResultJson
    FROM (
        SELECT o.OrderId FROM LocalWebOrders o LEFT JOIN LocalWebCancellationRequests r ON r.OrderId=o.OrderId
        WHERE o.UserId=p_UserId AND (p_Filter='all'
            OR (p_Filter='success' AND o.Status='CONFIRMED_LOCAL' AND (r.State IS NULL OR r.State='REJECTED'))
            OR (p_Filter='pending' AND r.State IN ('REQUESTED','APPROVED')))
        ORDER BY o.CreatedAtUtc DESC,o.OrderId LIMIT 20 OFFSET pageOffset
    ) filtered;
END$$

CREATE PROCEDURE LocalWeb_Cancellation_Request(IN p_UserId INT, IN p_SessionId CHAR(36), IN p_OrderId CHAR(36),
    IN p_RequestId CHAR(36), IN p_Reason VARCHAR(1000),
    OUT p_HttpStatus INT, OUT p_ResponseCode INT, OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE lockKey INT;
    DECLARE liveSession CHAR(36);
    DECLARE orderState VARCHAR(24);
    DECLARE startTime DATETIME;
    DECLARE amountValue BIGINT;
    DECLARE eligibility VARCHAR(20);
    DECLARE requestHash CHAR(64);
    DECLARE oldHash CHAR(64);
    DECLARE scopeKey VARCHAR(64);
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;
    SET p_HttpStatus=400,p_ResponseCode=-600,p_ResponseMessage='Yêu cầu hủy vé không hợp lệ.';
    IF p_OrderId IS NULL OR NOT IS_UUID(p_OrderId) OR p_RequestId IS NULL OR NOT IS_UUID(p_RequestId)
        OR NULLIF(TRIM(p_Reason),'') IS NULL THEN LEAVE main; END IF;
    START TRANSACTION;
    SELECT ID INTO lockKey FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
    SELECT UserId INTO lockKey FROM LocalCustomers WHERE UserId=p_UserId FOR UPDATE;
    SELECT cs.SessionId INTO liveSession FROM LocalCustomerSessions cs JOIN LocalCustomers c ON c.UserId=cs.UserId
    WHERE cs.UserId=p_UserId AND cs.SessionId=p_SessionId AND cs.RevokedAt IS NULL AND cs.ExpiresAt>LocalWeb_UtcNow()
        AND c.UserStatus=1 AND NOT c.IsDeleted FOR UPDATE;
    IF liveSession IS NULL THEN
        ROLLBACK; SET p_HttpStatus=401,p_ResponseCode=-8102,p_ResponseMessage='Phiên đăng nhập không hợp lệ.'; LEAVE main;
    END IF;
    SELECT o.Status,s.StartTime,o.TotalAmount INTO orderState,startTime,amountValue FROM LocalWebOrders o
    JOIN ShowSchedules s ON s.ScheduleId=o.ScheduleId WHERE o.OrderId=p_OrderId AND o.UserId=p_UserId FOR UPDATE;
    IF orderState IS NULL THEN
        ROLLBACK; SET p_HttpStatus=404,p_ResponseCode=-404,p_ResponseMessage='Không tìm thấy đơn vé.'; LEAVE main;
    END IF;
    SET scopeKey=CONCAT('CANCEL_REQUEST:',p_UserId),requestHash=SHA2(CAST(JSON_ARRAY(p_OrderId,p_Reason) AS CHAR),256);
    SELECT PayloadHash INTO oldHash FROM LocalWebOrderRequests WHERE ActorScope=scopeKey AND RequestId=p_RequestId;
    IF oldHash IS NOT NULL AND BINARY oldHash<>BINARY requestHash THEN
        ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Mã yêu cầu đã được sử dụng.'; LEAVE main;
    END IF;
    IF oldHash IS NULL THEN
        IF EXISTS (SELECT 1 FROM LocalWebCancellationRequests WHERE OrderId=p_OrderId) THEN
            ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Đơn vé đã có yêu cầu hủy.'; LEAVE main;
        END IF;
        SET eligibility=LocalWeb_CancellationEligibility(p_OrderId,orderState,startTime);
        IF eligibility<>'ELIGIBLE' THEN
            ROLLBACK;
            SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage=CASE eligibility
                WHEN 'USED' THEN 'Vé đã được sử dụng.'
                WHEN 'INACTIVE' THEN 'Đơn có vé không còn hiệu lực.'
                WHEN 'DEADLINE' THEN 'Yêu cầu phải được gửi trước giờ diễn ít nhất 7 ngày.'
                ELSE 'Đơn chưa phát hành vé.' END;
            LEAVE main;
        END IF;
        INSERT INTO LocalWebCancellationRequests(OrderId,Reason,Amount,RequestedAtUtc)
        VALUES(p_OrderId,p_Reason,amountValue,LocalWeb_UtcNow());
        INSERT INTO LocalWebOrderRequests VALUES(scopeKey,p_RequestId,requestHash,p_OrderId,LocalWeb_UtcNow());
    END IF;
    COMMIT;
    SET p_HttpStatus=200,p_ResponseCode=1,p_ResponseMessage='Success';
    SELECT JSON_OBJECT('CancellationState',State) AS ResultJson FROM LocalWebCancellationRequests WHERE OrderId=p_OrderId;
END$$

CREATE PROCEDURE LocalWeb_Cancellation_GetAdminRequests(IN p_Page INT,
    OUT p_HttpStatus INT, OUT p_ResponseCode INT, OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE pageOffset INT;
    SET p_HttpStatus=400,p_ResponseCode=-600,p_ResponseMessage='Số trang không hợp lệ.';
    IF p_Page IS NULL OR p_Page NOT BETWEEN 1 AND 100000 THEN LEAVE main; END IF;
    SET pageOffset=(p_Page-1)*20,p_HttpStatus=200,p_ResponseCode=1,p_ResponseMessage='Success';
    SELECT JSON_OBJECT('Total',(SELECT COUNT(*) FROM LocalWebCancellationRequests),'Page',p_Page,'Items',
        COALESCE(JSON_ARRAYAGG(JSON_OBJECT('OrderId',r.OrderId,'State',r.State,'Reason',r.Reason,'Amount',r.Amount,
            'RequestedAtUtc',DATE_FORMAT(r.RequestedAtUtc,'%Y-%m-%dT%H:%i:%s.%fZ'),'DecisionNote',r.DecisionNote,
            'RefundReference',r.RefundReference,'ShowName',s.ShowName,'CustomerName',o.CustomerName,'Source',o.Source)),JSON_ARRAY())) AS ResultJson
    FROM (SELECT * FROM LocalWebCancellationRequests
        ORDER BY CASE State WHEN 'REQUESTED' THEN 0 WHEN 'APPROVED' THEN 1 ELSE 2 END, RequestedAtUtc DESC,OrderId
        LIMIT 20 OFFSET pageOffset) r
    JOIN LocalWebOrders o ON o.OrderId=r.OrderId JOIN LocalScheduleRows s ON s.ScheduleId=o.ScheduleId;
END$$

CREATE PROCEDURE LocalWeb_Cancellation_Decide(IN p_OrderId CHAR(36), IN p_RequestId CHAR(36), IN p_State VARCHAR(12),
    IN p_Note VARCHAR(255), IN p_Reference VARCHAR(100), IN p_ActorId INT, IN p_Actor VARCHAR(50),
    OUT p_HttpStatus INT, OUT p_ResponseCode INT, OUT p_ResponseMessage VARCHAR(255))
main: BEGIN
    DECLARE lockKey INT;
    DECLARE stateValue VARCHAR(12);
    DECLARE showStart DATETIME;
    DECLARE orderState VARCHAR(24);
    DECLARE requestHash CHAR(64);
    DECLARE oldHash CHAR(64);
    DECLARE scopeKey VARCHAR(64);
    DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;
    SET p_HttpStatus=400,p_ResponseCode=-600,p_ResponseMessage='Thao tác không hợp lệ.';
    IF p_OrderId IS NULL OR NOT IS_UUID(p_OrderId) OR p_RequestId IS NULL OR NOT IS_UUID(p_RequestId)
        OR p_State IS NULL OR p_State NOT IN ('APPROVED','REJECTED','REFUNDED')
        OR (p_State='REFUNDED' AND NULLIF(TRIM(p_Reference),'') IS NULL)
        OR (p_State<>'REFUNDED' AND NULLIF(TRIM(p_Note),'') IS NULL) THEN LEAVE main; END IF;
    START TRANSACTION;
    SELECT ID INTO lockKey FROM cms_admin_local.LocalAdminMutex WHERE ID=1 FOR UPDATE;
    SELECT ID INTO lockKey FROM LocalP2Mutex WHERE ID=1 FOR UPDATE;
    IF NOT EXISTS(SELECT 1 FROM cms_admin_local.AdminUsers WHERE UserID=p_ActorId AND BINARY Username=BINARY p_Actor AND Status AND NOT IsLock AND NOT IsDeleted)
        OR NOT EXISTS(SELECT 1 FROM cms_admin_local.LocalRightsJson r JOIN cms_admin_local.AdminFunctions f ON f.FunctionID=r.FunctionID
            WHERE r.UserID=p_ActorId AND f.ActionName='TicketManager' AND r.HasAccess AND JSON_EXTRACT(r.Document,'$.is_update')=TRUE) THEN
        ROLLBACK; SET p_HttpStatus=403,p_ResponseCode=-403,p_ResponseMessage='Bạn không có quyền cập nhật yêu cầu hủy vé.'; LEAVE main;
    END IF;
    SELECT r.State,s.StartTime,o.Status INTO stateValue,showStart,orderState
    FROM LocalWebCancellationRequests r JOIN LocalWebOrders o ON o.OrderId=r.OrderId JOIN ShowSchedules s ON s.ScheduleId=o.ScheduleId
    WHERE r.OrderId=p_OrderId FOR UPDATE;
    IF stateValue IS NULL THEN
        ROLLBACK; SET p_HttpStatus=404,p_ResponseCode=-404,p_ResponseMessage='Không tìm thấy yêu cầu hủy vé.'; LEAVE main;
    END IF;
    SET scopeKey=CONCAT('CANCEL_DECISION:',p_ActorId),requestHash=SHA2(CAST(JSON_ARRAY(p_OrderId,p_State,p_Note,p_Reference) AS CHAR),256);
    SELECT PayloadHash INTO oldHash FROM LocalWebOrderRequests WHERE ActorScope=scopeKey AND RequestId=p_RequestId;
    IF oldHash IS NOT NULL AND BINARY oldHash<>BINARY requestHash THEN
        ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Mã yêu cầu đã được sử dụng.'; LEAVE main;
    END IF;
    IF oldHash IS NULL THEN
        IF (p_State='REFUNDED' AND stateValue<>'APPROVED') OR (p_State<>'REFUNDED' AND stateValue<>'REQUESTED') THEN
            ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Trạng thái yêu cầu đã thay đổi.'; LEAVE main;
        END IF;
        IF p_State='APPROVED' THEN
            IF orderState<>'CONFIRMED_LOCAL' OR LocalWeb_UtcNow()>=TIMESTAMPADD(HOUR,-7,showStart)
                OR NOT EXISTS (SELECT 1 FROM LocalWebOrderSeats WHERE OrderId=p_OrderId)
                OR EXISTS (SELECT 1 FROM LocalWebOrderSeats os LEFT JOIN LocalWebTickets t ON t.OrderId=os.OrderId AND t.SeatId=os.SeatId
                    WHERE os.OrderId=p_OrderId AND (t.TicketId IS NULL OR t.Status<>'ACTIVE' OR t.CheckInAtUtc IS NOT NULL)) THEN
                ROLLBACK; SET p_HttpStatus=409,p_ResponseCode=-1,p_ResponseMessage='Đơn không còn đủ điều kiện duyệt hủy vé.'; LEAVE main;
            END IF;
            UPDATE LocalWebTickets SET Status='REVOKED' WHERE OrderId=p_OrderId;
        END IF;
        IF p_State='REFUNDED' THEN
            UPDATE LocalWebCancellationRequests SET State=p_State,RefundedAtUtc=LocalWeb_UtcNow(),RefundedBy=p_ActorId,RefundReference=p_Reference
            WHERE OrderId=p_OrderId;
        ELSE
            UPDATE LocalWebCancellationRequests SET State=p_State,DecidedAtUtc=LocalWeb_UtcNow(),DecidedBy=p_ActorId,DecisionNote=p_Note
            WHERE OrderId=p_OrderId;
        END IF;
        INSERT INTO LocalWebOrderActions(OrderId,Action,Actor,Reason,ReferenceCode,CreatedAtUtc)
        VALUES(p_OrderId,CONCAT('REFUND_',p_State),p_Actor,p_Note,p_Reference,LocalWeb_UtcNow());
        INSERT INTO LocalWebOrderRequests VALUES(scopeKey,p_RequestId,requestHash,p_OrderId,LocalWeb_UtcNow());
    END IF;
    COMMIT;
    SET p_HttpStatus=200,p_ResponseCode=1,p_ResponseMessage='Success';
    SELECT JSON_OBJECT('State',State) AS ResultJson FROM LocalWebCancellationRequests WHERE OrderId=p_OrderId;
END$$
DELIMITER ;

INSERT INTO SchemaVersions(Version,Description) VALUES('35','Local web ticket cancellation requests and manual refund records');
